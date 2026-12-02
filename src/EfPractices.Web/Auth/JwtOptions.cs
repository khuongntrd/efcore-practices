namespace EfPractices.Web.Auth;

public sealed class JwtOptions
{
    public const string Section = "Jwt";
    public string Issuer { get; set; } = "efpractices";
    public string Audience { get; set; } = "efpractices-api";

    /// <summary>
    /// HMAC-SHA256 secret, at least 32 bytes. The value in appsettings.Development.json is for learning only.
    /// Real apps: `dotnet user-secrets set "Jwt:SigningKey" "..."`, environment variables or a key vault.
    /// </summary>
    public string SigningKey { get; set; } = "";
    public int AccessTokenMinutes { get; set; } = 15;
    public int RefreshTokenDays { get; set; } = 7;
}
