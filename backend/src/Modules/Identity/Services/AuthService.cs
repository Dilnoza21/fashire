using Fashire.Modules.Identity.Domain;
using Fashire.Shared.Results;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace Fashire.Modules.Identity.Services;

public sealed class AuthOptions
{
    public const string Section = "Auth";
    /// <summary>Enables one-click demo login endpoints (never enable in production).</summary>
    public bool EnableDemoLogin { get; set; }
}

/// <summary>Phone numbers of the seeded demo accounts (see DatabaseSeeder).</summary>
public static class DemoAccounts
{
    public const string Admin = "+998900000001";
    public const string ProDesigner = "+998900000002";
    public const string Designer = "+998900000003";
    public const string Client = "+998900000004";
    public const string Client2 = "+998900000005";
}

public sealed record SendOtpRequest(string Phone);
public sealed record SendOtpResponse(string Phone, bool Sandbox, string? Hint, int ExpiresInSeconds);
public sealed record VerifyOtpRequest(string Phone, string Code, UserRole? Role, string? FullName);
public sealed record DemoLoginRequest(UserRole Role, string? Phone);

public sealed record UserDto(Guid Id, string PhoneNumber, string FullName, string Role, int ViolationCount,
    DateTime? IsChatMutedUntil, DesignerSummaryDto? Designer);

public sealed record DesignerSummaryDto(bool IsPro, DateTime? ProExpiresAt, bool IsPromoted, DateTime? PromotedUntil,
    int CompletedOrdersCount, int SkillScore, decimal AvailableBalance, int? RemainingProposals,
    string Specialization, string City, string Bio, decimal Rating, int RatingCount);

public sealed record AuthResponse(string AccessToken, DateTime ExpiresAt, string RefreshToken, DateTime RefreshExpiresAt, bool IsNewUser, UserDto User);
public sealed record RefreshRequest(string RefreshToken);

public sealed class AuthService(DbContext db, OtpService otp, JwtTokenService jwt, RefreshTokenStore refreshTokens, IOptions<AuthOptions> authOptions, ISmsSenderInfo smsInfo)
{
    public async Task<Result<SendOtpResponse>> SendOtpAsync(SendOtpRequest req, CancellationToken ct)
    {
        if (!PhoneNumber.TryNormalize(req.Phone, out var phone))
            return Error.Validation("invalid_phone", "Telefon raqam noto'g'ri. Format: +998XXXXXXXXX");

        var (ok, retry) = await otp.SendAsync(phone, ct);
        if (!ok) return new Error("otp_cooldown", $"Kodni qayta yuborish uchun {retry} soniya kuting", ErrorKind.TooManyRequests);

        return new SendOtpResponse(phone, smsInfo.IsSandbox, smsInfo.IsSandbox ? $"Sandbox rejim: kod {smsInfo.SandboxCode}" : null, 300);
    }

    public async Task<Result<AuthResponse>> VerifyOtpAsync(VerifyOtpRequest req, CancellationToken ct)
    {
        if (!PhoneNumber.TryNormalize(req.Phone, out var phone))
            return Error.Validation("invalid_phone", "Telefon raqam noto'g'ri");
        if (!await otp.VerifyAsync(phone, req.Code, ct))
            return Error.Validation("invalid_code", "SMS kod noto'g'ri yoki muddati o'tgan");

        var user = await db.Set<User>().Include(u => u.DesignerProfile).FirstOrDefaultAsync(u => u.PhoneNumber == phone, ct);
        var isNew = false;
        if (user is null)
        {
            if (req.Role is null)
                return Error.Validation("role_required", "Yangi foydalanuvchi: rolni tanlang (Designer yoki Client)");
            if (req.Role == UserRole.Admin)
                return Error.Forbidden("Admin sifatida ro'yxatdan o'tib bo'lmaydi");

            user = new User
            {
                PhoneNumber = phone,
                FullName = string.IsNullOrWhiteSpace(req.FullName) ? $"Foydalanuvchi {phone[^4..]}" : req.FullName.Trim(),
                Role = req.Role.Value,
            };
            if (user.Role == UserRole.Designer) user.DesignerProfile = new DesignerProfile { UserId = user.Id };
            db.Add(user);
            await db.SaveChangesAsync(ct);
            isNew = true;
        }

        return await IssueAsync(user, isNew, ct);
    }

    public async Task<Result<AuthResponse>> DemoLoginAsync(DemoLoginRequest req, CancellationToken ct)
    {
        if (!authOptions.Value.EnableDemoLogin) return Error.Forbidden("Demo kirish o'chirilgan");
        var phone = req.Phone ?? req.Role switch
        {
            UserRole.Admin => DemoAccounts.Admin,
            UserRole.Designer => DemoAccounts.ProDesigner,
            _ => DemoAccounts.Client,
        };
        var user = await db.Set<User>().Include(u => u.DesignerProfile)
            .FirstOrDefaultAsync(u => u.PhoneNumber == phone && u.Role == req.Role, ct);
        return user is null ? Error.NotFound("Demo foydalanuvchi") : await IssueAsync(user, false, ct);
    }

    public async Task<Result<UserDto>> GetMeAsync(Guid userId, CancellationToken ct)
    {
        var user = await db.Set<User>().Include(u => u.DesignerProfile).FirstOrDefaultAsync(u => u.Id == userId, ct);
        return user is null ? Error.NotFound("Foydalanuvchi") : ToDto(user);
    }

    /// <summary>Exchanges a refresh token for a new access + refresh token pair (rotation; the old one stops working).</summary>
    public async Task<Result<AuthResponse>> RefreshAsync(RefreshRequest req, CancellationToken ct)
    {
        var userId = await refreshTokens.ConsumeAsync(req.RefreshToken, ct);
        if (userId is null) return new Error("invalid_refresh_token", "Sessiya muddati tugagan. Qaytadan kiring", ErrorKind.Forbidden);
        var user = await db.Set<User>().Include(u => u.DesignerProfile).FirstOrDefaultAsync(u => u.Id == userId, ct);
        return user is null ? Error.NotFound("Foydalanuvchi") : await IssueAsync(user, false, ct);
    }

    public async Task<Result> LogoutAsync(RefreshRequest req, CancellationToken ct)
    {
        await refreshTokens.RevokeAsync(req.RefreshToken, ct);
        return Result.Success();
    }

    private async Task<AuthResponse> IssueAsync(User user, bool isNew, CancellationToken ct)
    {
        var (token, exp) = jwt.Issue(user);
        var (refresh, refreshExp) = await refreshTokens.IssueAsync(user.Id, ct);
        return new AuthResponse(token, exp, refresh, refreshExp, isNew, ToDto(user));
    }

    public static UserDto ToDto(User u)
    {
        var now = DateTime.UtcNow;
        var p = u.DesignerProfile;
        return new UserDto(u.Id, u.PhoneNumber, u.FullName, u.Role.ToString(), u.ViolationCount, u.IsChatMutedUntil,
            p is null ? null : new DesignerSummaryDto(p.IsProActive(now), p.ProExpiresAt, p.IsPromotedActive(now), p.PromotedUntil,
                p.CompletedOrdersCount, p.SkillScore, p.AvailableBalance, p.RemainingProposals(now), p.Specialization, p.City, p.Bio,
                p.Rating, p.RatingCount));
    }
}

/// <summary>Small read-only view of the SMS adapter so API responses can hint the sandbox code.</summary>
public interface ISmsSenderInfo { bool IsSandbox { get; } string SandboxCode { get; } }
