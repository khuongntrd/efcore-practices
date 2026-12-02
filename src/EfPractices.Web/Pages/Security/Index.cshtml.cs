namespace EfPractices.Web.Pages.Security;

using System.Buffers.Binary;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using EfPractices.Web.Auth;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;

/// <summary>
/// Practices 47-49 in one page. Hashing vs encryption vs signing, with real output you can inspect.
/// Folder /Security requires a signed-in user (see AddRazorPages conventions in Program.cs).
/// </summary>
public class IndexModel(
    IPasswordHasher<ApplicationUser> hasher,
    UserManager<ApplicationUser> users,
    IDataProtectionProvider dataProtection,
    AuthDbContext authDb,
    TokenService tokens) : PageModel
{
    // ── input ──
    [BindProperty] public string Password { get; set; } = "Pass@word1";
    [BindProperty] public string PlainText { get; set; } = "order=42;amount=19.99";
    [BindProperty] public string Purpose { get; set; } = "EfPractices.Demo.v1";
    [BindProperty] public string? Payload { get; set; }
    [BindProperty] public int LifetimeSeconds { get; set; } = 30;

    // ── output ──
    public List<(string Label, string Value)> Output { get; } = [];
    public string? Section { get; private set; }
    public int KeyCount { get; private set; }

    public async Task OnGetAsync() => KeyCount = await authDb.DataProtectionKeys.CountAsync();

    // ───────── Practice 47: password hashing ─────────
    public async Task OnPostHashAsync()
    {
        Section = "hash";
        var user = (await users.GetUserAsync(User))!;
        var h1 = hasher.HashPassword(user, Password);
        var h2 = hasher.HashPassword(user, Password);
        Output.Add(("Hash #1", h1));
        Output.Add(("Hash #2 (same password!)", h2));
        Output.Add(("Why different?", "A new random 128-bit salt per hash. Equal passwords never produce equal hashes."));

        var bytes = Convert.FromBase64String(h1);
        Output.Add(("Format marker (byte 0)", $"0x{bytes[0]:X2} = Identity V3"));
        Output.Add(("PRF", ((KeyDerivationPrfName)BinaryPrimitives.ReadUInt32BigEndian(bytes.AsSpan(1))).ToString()));
        Output.Add(("Iterations", BinaryPrimitives.ReadUInt32BigEndian(bytes.AsSpan(5)).ToString("N0")));
        Output.Add(("Salt length", $"{BinaryPrimitives.ReadUInt32BigEndian(bytes.AsSpan(9))} bytes, then the 256-bit subkey"));
        Output.Add(("Verify(hash #1, same password)", hasher.VerifyHashedPassword(user, h1, Password).ToString()));
        Output.Add(("Verify(hash #1, wrong password)", hasher.VerifyHashedPassword(user, h1, Password + "x").ToString()));
        Output.Add(("Your stored hash (AspNetUsers.PasswordHash)", user.PasswordHash ?? "(none)"));
        await OnGetAsync();
    }

    private enum KeyDerivationPrfName : uint { HMACSHA1 = 0, HMACSHA256 = 1, HMACSHA512 = 2 }

    // ───────── Practice 48: Data Protection ─────────
    public async Task OnPostProtectAsync()
    {
        Section = "dp";
        var protector = dataProtection.CreateProtector(Purpose);
        Payload = protector.Protect(PlainText);
        Output.Add(("Protect(\"" + PlainText + "\")", Payload));
        Output.Add(("Unprotect (same purpose)", protector.Unprotect(Payload)));
        try
        {
            dataProtection.CreateProtector(Purpose + ".other").Unprotect(Payload);
        }
        catch (CryptographicException ex)
        {
            Output.Add(("Unprotect (different purpose)", "❌ " + ex.Message));
        }

        var timed = protector.ToTimeLimitedDataProtector();
        var expiring = timed.Protect(PlainText, TimeSpan.FromSeconds(LifetimeSeconds));
        Output.Add(($"Time-limited ({LifetimeSeconds}s) — paste into 'Unprotect' below", expiring));
        await OnGetAsync();
    }

    public async Task OnPostUnprotectAsync()
    {
        Section = "dp";
        try
        {
            var value = Payload?.Length > 0 ? dataProtection.CreateProtector(Purpose).ToTimeLimitedDataProtector().Unprotect(Payload, out var exp) : "";
            Output.Add(("Unprotected", value));
        }
        catch (CryptographicException ex)
        {
            Output.Add(("Failed", ex.Message + " (expired, tampered, wrong purpose, or not time-limited)"));
        }
        await OnGetAsync();
    }

    // ───────── Practice 49: Identity tokens + JWT ─────────
    public async Task OnPostIdentityTokensAsync()
    {
        Section = "tokens";
        var user = (await users.GetUserAsync(User))!;
        var confirm = await users.GenerateEmailConfirmationTokenAsync(user);
        var reset = await users.GeneratePasswordResetTokenAsync(user);
        Output.Add(("Email confirmation token", confirm));
        Output.Add(("Valid for email confirmation?", (await users.VerifyUserTokenAsync(user, TokenOptions.DefaultProvider, UserManager<ApplicationUser>.ConfirmEmailTokenPurpose, confirm)).ToString()));
        Output.Add(("Same token valid for password reset?", (await users.VerifyUserTokenAsync(user, TokenOptions.DefaultProvider, UserManager<ApplicationUser>.ResetPasswordTokenPurpose, confirm)).ToString()));
        Output.Add(("Password reset token", reset));
        Output.Add(("How?", "DataProtectorTokenProvider: Data Protection payload containing user id, purpose, timestamp and the SecurityStamp. Changing the password rotates the SecurityStamp => old tokens die."));
        Output.Add(("SecurityStamp (AspNetUsers)", user.SecurityStamp ?? ""));
        await OnGetAsync();
    }

    public async Task OnPostJwtAsync()
    {
        Section = "jwt";
        var user = (await users.GetUserAsync(User))!;
        var pair = await tokens.IssueAsync(user);
        var parts = pair.AccessToken.Split('.');
        Output.Add(("Access token (JWT)", pair.AccessToken));
        Output.Add(("Header (base64url-decoded)", Pretty(Base64UrlEncoder.Decode(parts[0]))));
        Output.Add(("Payload (base64url-decoded — NOT encrypted!)", Pretty(Base64UrlEncoder.Decode(parts[1]))));
        Output.Add(("Signature", parts[2] + "  ← HMAC-SHA256(header.payload, Jwt:SigningKey)"));
        Output.Add(("Refresh token (shown ONCE)", pair.RefreshToken));
        Output.Add(("Stored in RefreshTokens.TokenHash", TokenService.Hash(pair.RefreshToken)));
        Output.Add(("Try it", $"curl -H \"Authorization: Bearer {pair.AccessToken[..20]}...\" {Request.Scheme}://{Request.Host}/api/auth/me"));
        await OnGetAsync();
    }

    private static string Pretty(string json) =>
        JsonSerializer.Serialize(JsonDocument.Parse(json).RootElement, new JsonSerializerOptions { WriteIndented = true });
}
