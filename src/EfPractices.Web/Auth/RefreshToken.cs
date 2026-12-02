namespace EfPractices.Web.Auth;

/// <summary>
/// Practice 49: refresh tokens are stored HASHED (SHA-256), like passwords: a leaked DB backup
/// must not give an attacker usable tokens. Rotation: every refresh revokes the old token.
/// </summary>
public class RefreshToken
{
    public int Id { get; set; }
    public required string UserId { get; set; }
    public ApplicationUser User { get; set; } = null!;
    public required string TokenHash { get; set; }
    public DateTime CreatedAtUtc { get; set; }
    public DateTime ExpiresAtUtc { get; set; }
    public DateTime? RevokedAtUtc { get; set; }
    public string? ReplacedByTokenHash { get; set; }
    public bool IsActive(DateTime nowUtc) => RevokedAtUtc is null && nowUtc < ExpiresAtUtc;
}
