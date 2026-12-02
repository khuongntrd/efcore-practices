namespace EfPractices.Web.Auth;

using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;

public sealed record TokenPair(string AccessToken, DateTime AccessTokenExpiresAtUtc, string RefreshToken, DateTime RefreshTokenExpiresAtUtc);

/// <summary>
/// Practice 49: issue short-lived JWT access tokens + long-lived, rotated, hashed refresh tokens.
/// A JWT is SIGNED (tamper-proof) but NOT ENCRYPTED: anyone can base64-decode the payload. No secrets inside!
/// </summary>
public sealed class TokenService(
    AuthDbContext db,
    UserManager<ApplicationUser> users,
    IOptions<JwtOptions> options,
    TimeProvider clock)
{
    private readonly JwtOptions _jwt = options.Value;

    public static SymmetricSecurityKey CreateSigningKey(string secret) => new(Encoding.UTF8.GetBytes(secret));

    public async Task<TokenPair> IssueAsync(ApplicationUser user, CancellationToken ct = default)
    {
        var now = clock.GetUtcNow().UtcDateTime;
        var access = await CreateAccessTokenAsync(user, now);
        var (refresh, refreshEntity) = CreateRefreshToken(user.Id, now);
        db.RefreshTokens.Add(refreshEntity);
        await db.SaveChangesAsync(ct);
        return new TokenPair(access.Token, access.ExpiresAt, refresh, refreshEntity.ExpiresAtUtc);
    }

    /// <summary>Rotation + reuse detection: presenting an already-rotated token revokes the whole family.</summary>
    public async Task<TokenPair?> RefreshAsync(string refreshToken, CancellationToken ct = default)
    {
        var now = clock.GetUtcNow().UtcDateTime;
        var hash = Hash(refreshToken);
        var stored = await db.RefreshTokens.Include(t => t.User).SingleOrDefaultAsync(t => t.TokenHash == hash, ct);
        if (stored is null) return null;

        if (!stored.IsActive(now))
        {
            if (stored.ReplacedByTokenHash is not null)   // reuse of a rotated token => likely stolen
            {
                await db.RefreshTokens.Where(t => t.UserId == stored.UserId && t.RevokedAtUtc == null)
                    .ExecuteUpdateAsync(s => s.SetProperty(t => t.RevokedAtUtc, now), ct);
            }
            return null;
        }

        var access = await CreateAccessTokenAsync(stored.User, now);
        var (newRefresh, newEntity) = CreateRefreshToken(stored.UserId, now);
        stored.RevokedAtUtc = now;
        stored.ReplacedByTokenHash = newEntity.TokenHash;
        db.RefreshTokens.Add(newEntity);
        await db.SaveChangesAsync(ct);
        return new TokenPair(access.Token, access.ExpiresAt, newRefresh, newEntity.ExpiresAtUtc);
    }

    public async Task<bool> RevokeAsync(string refreshToken, CancellationToken ct = default)
    {
        var hash = Hash(refreshToken);
        var now = clock.GetUtcNow().UtcDateTime;
        return await db.RefreshTokens.Where(t => t.TokenHash == hash && t.RevokedAtUtc == null)
            .ExecuteUpdateAsync(s => s.SetProperty(t => t.RevokedAtUtc, now), ct) > 0;
    }

    private async Task<(string Token, DateTime ExpiresAt)> CreateAccessTokenAsync(ApplicationUser user, DateTime now)
    {
        var claims = new List<Claim>
        {
            new(JwtRegisteredClaimNames.Sub, user.Id),
            new(JwtRegisteredClaimNames.Email, user.Email ?? ""),
            new(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString()),
            new(ClaimTypes.Name, user.UserName ?? ""),
        };
        claims.AddRange((await users.GetRolesAsync(user)).Select(r => new Claim(ClaimTypes.Role, r)));

        var expires = now.AddMinutes(_jwt.AccessTokenMinutes);
        var token = new JwtSecurityToken(
            issuer: _jwt.Issuer,
            audience: _jwt.Audience,
            claims: claims,
            notBefore: now,
            expires: expires,
            signingCredentials: new SigningCredentials(CreateSigningKey(_jwt.SigningKey), SecurityAlgorithms.HmacSha256));
        return (new JwtSecurityTokenHandler().WriteToken(token), expires);
    }

    private (string Plain, RefreshToken Entity) CreateRefreshToken(string userId, DateTime now)
    {
        var plain = Base64UrlEncoder.Encode(RandomNumberGenerator.GetBytes(64));   // 512 bits of CSPRNG randomness
        return (plain, new RefreshToken
        {
            UserId = userId,
            TokenHash = Hash(plain),
            CreatedAtUtc = now,
            ExpiresAtUtc = now.AddDays(_jwt.RefreshTokenDays),
        });
    }

    /// <summary>SHA-256 is fine here (high-entropy random input). Passwords need a SLOW hash (PBKDF2) instead.</summary>
    public static string Hash(string token) => Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(token)));
}
