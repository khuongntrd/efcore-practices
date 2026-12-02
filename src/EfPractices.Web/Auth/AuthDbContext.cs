namespace EfPractices.Web.Auth;

using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.DataProtection.EntityFrameworkCore;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

/// <summary>
/// Practice 46: a SECOND DbContext for security data, with its migrations inside the web project
/// (Data/AuthMigrations) — compare with AppDbContext whose migrations live in a separate assembly.
///   dotnet ef migrations add X -p src/EfPractices.Web -c AuthDbContext -o Data/AuthMigrations
/// Practice 48: also stores the Data Protection key ring (IDataProtectionKeyContext).
/// </summary>
public class AuthDbContext(DbContextOptions<AuthDbContext> options, IDataProtectionProvider? dataProtection = null)
    : IdentityDbContext<ApplicationUser>(options), IDataProtectionKeyContext
{
    public const string TaxCodePurpose = "EfPractices.ApplicationUser.TaxCode.v1";

    public DbSet<RefreshToken> RefreshTokens => Set<RefreshToken>();
    public DbSet<DataProtectionKey> DataProtectionKeys => Set<DataProtectionKey>();

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);   // REQUIRED: configures all AspNet* Identity tables

        builder.Entity<ApplicationUser>(u =>
        {
            u.Property(x => x.DisplayName).HasMaxLength(100);
            var taxCode = u.Property(x => x.TaxCode).HasMaxLength(1000);   // ciphertext is much longer than plaintext
            if (dataProtection is not null)
                taxCode.HasConversion(new ProtectedStringConverter(dataProtection.CreateProtector(TaxCodePurpose)));
        });

        builder.Entity<RefreshToken>(t =>
        {
            t.Property(x => x.TokenHash).HasMaxLength(64);
            t.Property(x => x.ReplacedByTokenHash).HasMaxLength(64);
            t.HasIndex(x => x.TokenHash).IsUnique();
            t.HasOne(x => x.User).WithMany(u => u.RefreshTokens).HasForeignKey(x => x.UserId).OnDelete(DeleteBehavior.Cascade);
        });
    }
}
