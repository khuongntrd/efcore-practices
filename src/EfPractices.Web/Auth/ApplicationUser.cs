namespace EfPractices.Web.Auth;

using Microsoft.AspNetCore.Identity;

/// <summary>Practice 46: extend the Identity user with your own columns (becomes AspNetUsers columns).</summary>
public class ApplicationUser : IdentityUser
{
    [PersonalData] public string? DisplayName { get; set; }

    /// <summary>
    /// Practice 50: sensitive value encrypted at rest with ASP.NET Core Data Protection
    /// via a value converter (see AuthDbContext). The DB column only ever holds ciphertext.
    /// </summary>
    [PersonalData] public string? TaxCode { get; set; }

    public List<RefreshToken> RefreshTokens { get; set; } = [];
}
