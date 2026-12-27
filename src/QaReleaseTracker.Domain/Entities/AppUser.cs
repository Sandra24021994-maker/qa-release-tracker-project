namespace QaReleaseTracker.Domain.Entities;

public class AppUser
{
    public int Id { get; set; }
    public string Username { get; set; } = string.Empty;
    public string DisplayName { get; set; } = string.Empty;
    public string PasswordHash { get; set; } = string.Empty;
    public int FailedLoginCount { get; set; }
    public DateTime? LockoutUntil { get; set; }
    public DateTime CreatedAt { get; set; }

    public bool IsLockedOut(DateTime utcNow) =>
        LockoutUntil is not null && LockoutUntil > utcNow;
}
