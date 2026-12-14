using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using Fashire.Modules.Billing.Domain;
using Fashire.Modules.Billing.Gateways;
using Fashire.Modules.Billing.Services;
using Fashire.Shared.Payments;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace Fashire.Modules.Billing.Merchant;

/// <summary>
/// Payme Merchant API (JSON-RPC 2.0) endpoint logic: CheckPerformTransaction, CreateTransaction, PerformTransaction,
/// CancelTransaction, CheckTransaction, GetStatement. Payme calls these server-to-server with Basic auth "Paycom:{key}".
/// Our Transaction.Id is passed by the checkout link as account.transaction_id; amounts are in tiyin (1 so'm = 100 tiyin).
/// Every method is idempotent as required by Payme.
/// </summary>
public sealed class PaymeMerchantService(DbContext db, BillingService billing, IOptions<PaymentOptions> options, ILogger<PaymeMerchantService> logger)
{
    public const int StateCreated = 1, StatePerformed = 2, StateCancelled = -1, StateCancelledAfterPerform = -2;
    private static readonly TimeSpan CreateTimeout = TimeSpan.FromHours(12);

    // Payme error codes
    private const int ErrInvalidAmount = -31001, ErrTxNotFound = -31003, ErrCannotCancel = -31007, ErrCannotPerform = -31008,
        ErrAccount = -31050, ErrAccountBusy = -31051, ErrMethodNotFound = -32601, ErrAuth = -32504, ErrParse = -32700, ErrRequest = -32600;

    private PaymeOptions O => options.Value.Payme;

    public bool IsAuthorized(string? authorizationHeader)
    {
        if (string.IsNullOrWhiteSpace(O.SecretKey) || authorizationHeader is null || !authorizationHeader.StartsWith("Basic ", StringComparison.OrdinalIgnoreCase))
            return false;
        try
        {
            var decoded = Encoding.UTF8.GetString(Convert.FromBase64String(authorizationHeader[6..].Trim()));
            var expected = $"Paycom:{O.SecretKey}";
            return System.Security.Cryptography.CryptographicOperations.FixedTimeEquals(Encoding.UTF8.GetBytes(decoded), Encoding.UTF8.GetBytes(expected));
        }
        catch (FormatException) { return false; }
    }

    public async Task<JsonObject> HandleAsync(string rawBody, string? authorizationHeader, CancellationToken ct)
    {
        JsonNode? id = null;
        try
        {
            JsonObject request;
            try { request = JsonNode.Parse(rawBody)!.AsObject(); }
            catch (JsonException) { return Error(null, ErrParse, "Parse error"); }

            id = request["id"]?.DeepClone();
            if (!IsAuthorized(authorizationHeader)) return Error(id, ErrAuth, "Insufficient privilege to perform this method");

            var method = request["method"]?.GetValue<string>();
            var p = request["params"] as JsonObject;
            if (method is null || p is null) return Error(id, ErrRequest, "Invalid request");

            return method switch
            {
                "CheckPerformTransaction" => await CheckPerformAsync(id, p, ct),
                "CreateTransaction" => await CreateAsync(id, p, ct),
                "PerformTransaction" => await PerformAsync(id, p, ct),
                "CancelTransaction" => await CancelAsync(id, p, ct),
                "CheckTransaction" => await CheckAsync(id, p, ct),
                "GetStatement" => await StatementAsync(id, p, ct),
                _ => Error(id, ErrMethodNotFound, $"Method {method} not found"),
            };
        }
        catch (Exception ex) when (ex is InvalidOperationException or FormatException or KeyNotFoundException or NullReferenceException)
        {
            logger.LogWarning(ex, "Invalid Payme request");
            return Error(id, ErrRequest, "Invalid request");
        }
    }

    private async Task<JsonObject> CheckPerformAsync(JsonNode? id, JsonObject p, CancellationToken ct)
    {
        var (tx, error) = await ValidateAccountAsync(id, p, ct);
        return error ?? Ok(id, new JsonObject { ["allow"] = true });
    }

    private async Task<JsonObject> CreateAsync(JsonNode? id, JsonObject p, CancellationToken ct)
    {
        var paymeId = p["id"]!.GetValue<string>();
        var time = p["time"]!.GetValue<long>();

        var existing = await db.Set<Transaction>().FirstOrDefaultAsync(t => t.Provider == Providers.Payme && t.ExternalId == paymeId, ct);
        if (existing is not null)
        {
            if (existing.ProviderState != StateCreated) return Error(id, ErrCannotPerform, "Transaction is not in created state");
            if (IsExpired(existing))
            {
                await CancelInternalAsync(existing, 4, ct);
                return Error(id, ErrCannotPerform, "Transaction timed out");
            }
            return Ok(id, new JsonObject { ["create_time"] = existing.ProviderCreateTime, ["transaction"] = existing.Id.ToString("N"), ["state"] = StateCreated });
        }

        var (tx, error) = await ValidateAccountAsync(id, p, ct);
        if (error is not null) return error;
        if (tx!.ProviderState == StateCreated && tx.ExternalId != paymeId)
            return Error(id, ErrAccountBusy, "Another Payme transaction is already in progress for this payment", "transaction_id");

        tx.ExternalId = paymeId;
        tx.ProviderCreateTime = time;
        tx.ProviderState = StateCreated;
        await db.SaveChangesAsync(ct);
        return Ok(id, new JsonObject { ["create_time"] = time, ["transaction"] = tx.Id.ToString("N"), ["state"] = StateCreated });
    }

    private async Task<JsonObject> PerformAsync(JsonNode? id, JsonObject p, CancellationToken ct)
    {
        var tx = await FindByPaymeIdAsync(p, ct);
        if (tx is null) return Error(id, ErrTxNotFound, "Transaction not found");

        if (tx.ProviderState == StateCreated)
        {
            if (IsExpired(tx))
            {
                await CancelInternalAsync(tx, 4, ct);
                return Error(id, ErrCannotPerform, "Transaction timed out");
            }
            tx.ProviderState = StatePerformed;
            tx.ProviderPerformTime = DateTime.UtcNow;
            await billing.CompleteTransactionAsync(tx, tx.ExternalId, ct); // applies escrow / PRO / Top / boost
            await db.SaveChangesAsync(ct);
        }
        if (tx.ProviderState == StatePerformed)
            return Ok(id, new JsonObject { ["transaction"] = tx.Id.ToString("N"), ["perform_time"] = Ms(tx.ProviderPerformTime), ["state"] = StatePerformed });

        return Error(id, ErrCannotPerform, "Transaction was cancelled");
    }

    private async Task<JsonObject> CancelAsync(JsonNode? id, JsonObject p, CancellationToken ct)
    {
        var tx = await FindByPaymeIdAsync(p, ct);
        if (tx is null) return Error(id, ErrTxNotFound, "Transaction not found");
        var reason = p["reason"]?.GetValue<int>() ?? 0;

        if (tx.ProviderState == StateCreated) await CancelInternalAsync(tx, reason, ct);
        else if (tx.ProviderState == StatePerformed)
            // The purchase has already been applied (escrow funded / PRO activated…). Refunds go through the dispute flow.
            return Error(id, ErrCannotCancel, "Order already fulfilled; cancellation is not possible");

        return Ok(id, new JsonObject { ["transaction"] = tx.Id.ToString("N"), ["cancel_time"] = Ms(tx.ProviderCancelTime), ["state"] = tx.ProviderState });
    }

    private async Task<JsonObject> CheckAsync(JsonNode? id, JsonObject p, CancellationToken ct)
    {
        var tx = await FindByPaymeIdAsync(p, ct);
        return tx is null ? Error(id, ErrTxNotFound, "Transaction not found") : Ok(id, Describe(tx, includeAccount: false));
    }

    private async Task<JsonObject> StatementAsync(JsonNode? id, JsonObject p, CancellationToken ct)
    {
        var from = p["from"]!.GetValue<long>();
        var to = p["to"]!.GetValue<long>();
        var list = await db.Set<Transaction>().AsNoTracking()
            .Where(t => t.Provider == Providers.Payme && t.ProviderCreateTime >= from && t.ProviderCreateTime <= to)
            .OrderBy(t => t.ProviderCreateTime).ToListAsync(ct);
        var arr = new JsonArray();
        foreach (var t in list) arr.Add(Describe(t, includeAccount: true));
        return Ok(id, new JsonObject { ["transactions"] = arr });
    }

    // ---------- helpers ----------

    private async Task<(Transaction? tx, JsonObject? error)> ValidateAccountAsync(JsonNode? id, JsonObject p, CancellationToken ct)
    {
        var amount = p["amount"]!.GetValue<long>();
        var accountId = p["account"]?["transaction_id"]?.GetValue<string>();
        if (!Guid.TryParse(accountId, out var txId)) return (null, Error(id, ErrAccount, "Payment not found", "transaction_id"));

        var tx = await db.Set<Transaction>().FirstOrDefaultAsync(t => t.Id == txId, ct);
        if (tx is null || tx.Provider != Providers.Payme || Transaction.PurposeOf(tx.Type) is null)
            return (null, Error(id, ErrAccount, "Payment not found", "transaction_id"));
        if (tx.Status != TransactionStatus.Pending)
            return (null, Error(id, ErrAccountBusy, "Payment is already completed or cancelled", "transaction_id"));
        if ((long)(tx.Amount * 100) != amount) return (null, Error(id, ErrInvalidAmount, "Incorrect amount"));
        return (tx, null);
    }

    private Task<Transaction?> FindByPaymeIdAsync(JsonObject p, CancellationToken ct)
    {
        var paymeId = p["id"]!.GetValue<string>();
        return db.Set<Transaction>().FirstOrDefaultAsync(t => t.Provider == Providers.Payme && t.ExternalId == paymeId, ct);
    }

    private static bool IsExpired(Transaction tx) =>
        tx.ProviderCreateTime is { } created && DateTimeOffset.UtcNow - DateTimeOffset.FromUnixTimeMilliseconds(created) > CreateTimeout;

    private async Task CancelInternalAsync(Transaction tx, int reason, CancellationToken ct)
    {
        tx.ProviderState = StateCancelled;
        tx.ProviderCancelTime = DateTime.UtcNow;
        tx.ProviderCancelReason = reason;
        tx.MarkFailed();
        await db.SaveChangesAsync(ct);
    }

    private static JsonObject Describe(Transaction t, bool includeAccount)
    {
        var o = new JsonObject
        {
            ["create_time"] = t.ProviderCreateTime ?? 0,
            ["perform_time"] = Ms(t.ProviderPerformTime),
            ["cancel_time"] = Ms(t.ProviderCancelTime),
            ["transaction"] = t.Id.ToString("N"),
            ["state"] = t.ProviderState,
            ["reason"] = t.ProviderCancelReason,
        };
        if (includeAccount)
        {
            o["id"] = t.ExternalId;
            o["time"] = t.ProviderCreateTime;
            o["amount"] = (long)(t.Amount * 100);
            o["account"] = new JsonObject { ["transaction_id"] = t.Id.ToString("N") };
        }
        return o;
    }

    private static long Ms(DateTime? d) => d is null ? 0 : new DateTimeOffset(DateTime.SpecifyKind(d.Value, DateTimeKind.Utc)).ToUnixTimeMilliseconds();

    private static JsonObject Ok(JsonNode? id, JsonObject result) => new() { ["jsonrpc"] = "2.0", ["id"] = id?.DeepClone(), ["result"] = result };

    private static JsonObject Error(JsonNode? id, int code, string message, string? data = null) => new()
    {
        ["jsonrpc"] = "2.0",
        ["id"] = id?.DeepClone(),
        ["error"] = new JsonObject
        {
            ["code"] = code,
            ["message"] = new JsonObject { ["uz"] = message, ["ru"] = message, ["en"] = message },
            ["data"] = data,
        },
    };
}
