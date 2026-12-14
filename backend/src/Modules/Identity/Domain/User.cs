using Fashire.Shared.Domain;

namespace Fashire.Modules.Identity.Domain;

public enum UserRole { Designer = 0, Client = 1, Admin = 2 }

public class User : BaseEntity
{
    public const int MaxViolationsBeforeMute = 3;
    public static readonly TimeSpan MuteDuration = TimeSpan.FromHours(24);

    public string PhoneNumber { get; set; } = default!;
    public string FullName { get; set; } = default!;
    public UserRole Role { get; set; }
    public int ViolationCount { get; set; }
    public DateTime? IsChatMutedUntil { get; set; }

    public DesignerProfile? DesignerProfile { get; set; }

    public bool IsMuted(DateTime now) => IsChatMutedUntil is { } until && until > now;

    /// <summary>Registers an Anti-Leak violation. Every 3rd violation mutes the chat for 24h. Returns true when muted.</summary>
    public bool RegisterViolation(DateTime now)
    {
        ViolationCount++;
        if (ViolationCount % MaxViolationsBeforeMute != 0) return false;
        IsChatMutedUntil = now.Add(MuteDuration);
        return true;
    }
}
