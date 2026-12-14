using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using Fashire.Modules.Billing.Domain;
using Fashire.Modules.Billing.Gateways;
using Fashire.Modules.Billing.Services;
using Fashire.Shared.Payments;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace Fashire.Modules.Billing.Merchant;

/// <summary>Click SHOP-API request (application/x-www-form-urlencoded) for both Prepare (action=0) and Complete (action=1).</summary>
public sealed record ClickRequest(
    long ClickTransId, long ServiceId, long ClickPaydocId, string MerchantTransId, string Amount, int Action,
    int Error, string? ErrorNote, string SignTime, string SignString, long? MerchantPrepareId)
{
    public static ClickRequest FromForm(IReadOnlyDictionary<string, string> f)
    {
        string Get(string k) => f.TryGetValue(k, out var v) ? v : throw new KeyNotFoundException(k);
        return new ClickRequest(long.Parse(Get("click_trans_id")), long.Parse(Get("service_id")),
            f.TryGetValue("click_paydoc_id", out var pd) && long.TryParse(pd, out var pdi) ? pdi : 0,
            Get("merchant_trans_id"), Get("amount"), int.Parse(Get("action")),
            f.TryGetValue("error", out var e) && int.TryParse(e, out var ei) ? ei : 0, f.GetValueOrDefault("error_note"),
            Get("sign_time"), Get("sign_string"),
            f.TryGetValue("merchant_prepare_id", out var mp) && long.TryParse(mp, out var mpi) ? mpi : null);
    }
}

/// <summary>
/// Click SHOP-API callbacks. Signature: md5(click_trans_id + service_id + SECRET_KEY + merchant_trans_id
/// [+ merchant_prepare_id for Complete] + amount + action + sign_time). merchant_trans_id is our Transaction.Id.
/// Idempotent: repeated Complete for a paid transaction returns -4 "Already paid" without applying the purchase twice.
/// </summary>
public sealed class ClickMerchantService(DbContext db, BillingService billing, IOptions<PaymentOptions> options)
{
    public const int Success = 0, SignFailed = -1, IncorrectAmount = -2, ActionNotFound = -3, AlreadyPaid = -4,
        OrderNotFound = -5, TransactionNotFound = -6, BadRequest = -8, Cancelled = -9;

    private ClickOptions O => options.Value.Click;

    public static string Sign(ClickRequest r, string secret) =>
        Md5($"{r.ClickTransId}{r.ServiceId}{secret}{r.MerchantTransId}{(r.Action == 1 ? r.MerchantPrepareId?.ToString() : "")}{r.Amount}{r.Action}{r.SignTime}");

    public async Task<Dictionary<string, object?>> PrepareAsync(ClickRequest r, CancellationToken ct)
    {
        var (tx, err) = await ValidateAsync(r, expectedAction: 0, ct);
        if (err is not null) return err;

        if (tx!.ProviderPrepareId is null)
        {
            tx.ProviderPrepareId = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
            tx.ExternalId = r.ClickTransId.ToString(CultureInfo.InvariantCulture);
            await db.SaveChangesAsync(ct);
        }
        return Response(r, Success, "Success", ("merchant_prepare_id", tx.ProviderPrepareId));
    }

    public async Task<Dictionary<string, object?>> CompleteAsync(ClickRequest r, CancellationToken ct)
    {
        var (tx, err) = await ValidateAsync(r, expectedAction: 1, ct);
        if (err is not null) return err;
        if (tx!.ProviderPrepareId is null || tx.ProviderPrepareId != r.MerchantPrepareId)
            return Response(r, TransactionNotFound, "Transaction does not exist");

        if (r.Error < 0)
        {
            // Click reports the payment failed / was cancelled on its side.
            tx.MarkFailed();
            await db.SaveChangesAsync(ct);
            return Response(r, Cancelled, "Transaction cancelled", ("merchant_confirm_id", tx.ProviderPrepareId));
        }

        await billing.CompleteTransactionAsync(tx, r.ClickTransId.ToString(CultureInfo.InvariantCulture), ct);
        await db.SaveChangesAsync(ct);
        return Response(r, Success, "Success", ("merchant_confirm_id", tx.ProviderPrepareId));
    }

    private async Task<(Transaction? tx, Dictionary<string, object?>? error)> ValidateAsync(ClickRequest r, int expectedAction, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(O.SecretKey) || !string.Equals(Sign(r, O.SecretKey), r.SignString, StringComparison.OrdinalIgnoreCase))
            return (null, Response(r, SignFailed, "SIGN CHECK FAILED!"));
        if (r.Action != expectedAction) return (null, Response(r, ActionNotFound, "Action not found"));
        if (O.ServiceId is not null && r.ServiceId.ToString(CultureInfo.InvariantCulture) != O.ServiceId)
            return (null, Response(r, BadRequest, "Error in request from click"));
        if (!Guid.TryParse(r.MerchantTransId, out var txId)) return (null, Response(r, OrderNotFound, "User does not exist"));

        var tx = await db.Set<Transaction>().FirstOrDefaultAsync(t => t.Id == txId, ct);
        if (tx is null || tx.Provider != Providers.Click || Transaction.PurposeOf(tx.Type) is null)
            return (null, Response(r, OrderNotFound, "User does not exist"));
        if (tx.Status == TransactionStatus.Completed) return (null, Response(r, AlreadyPaid, "Already paid"));
        if (tx.Status == TransactionStatus.Failed) return (null, Response(r, Cancelled, "Transaction cancelled"));
        if (!decimal.TryParse(r.Amount, NumberStyles.Number, CultureInfo.InvariantCulture, out var amount) || amount != tx.Amount)
            return (null, Response(r, IncorrectAmount, "Incorrect parameter amount"));
        return (tx, null);
    }

    private static Dictionary<string, object?> Response(ClickRequest r, int error, string note, params (string Key, object? Value)[] extra)
    {
        var d = new Dictionary<string, object?>
        {
            ["click_trans_id"] = r.ClickTransId,
            ["merchant_trans_id"] = r.MerchantTransId,
            ["error"] = error,
            ["error_note"] = note,
        };
        foreach (var (k, v) in extra) d[k] = v;
        return d;
    }

    private static string Md5(string s) => Convert.ToHexStringLower(MD5.HashData(Encoding.UTF8.GetBytes(s)));
}
