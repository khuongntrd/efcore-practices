namespace EfPractices.Tests;

using System.Security.Cryptography;
using EfPractices.Web.Auth;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Identity;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

public class SecurityTests
{
    [Fact]
    public void Password_hashes_are_salted_and_verifiable()
    {
        var hasher = new PasswordHasher<ApplicationUser>();
        var user = new ApplicationUser();
        var h1 = hasher.HashPassword(user, "Pass@word1");
        var h2 = hasher.HashPassword(user, "Pass@word1");

        Assert.NotEqual(h1, h2);                                   // random salt
        Assert.Equal(PasswordVerificationResult.Success, hasher.VerifyHashedPassword(user, h1, "Pass@word1"));
        Assert.Equal(PasswordVerificationResult.Failed, hasher.VerifyHashedPassword(user, h1, "wrong"));
    }

    [Fact]
    public void Data_protection_purposes_isolate_payloads()
    {
        var provider = new EphemeralDataProtectionProvider();
        var payload = provider.CreateProtector("A").Protect("secret");
        Assert.Equal("secret", provider.CreateProtector("A").Unprotect(payload));
        Assert.ThrowsAny<CryptographicException>(() => provider.CreateProtector("B").Unprotect(payload));
    }

    [Fact]
    public async Task TaxCode_is_ciphertext_in_the_database_and_plaintext_in_code()
    {
        await using var connection = new SqliteConnection("Data Source=:memory:");
        await connection.OpenAsync();
        var options = new DbContextOptionsBuilder<AuthDbContext>().UseSqlite(connection).Options;
        var dp = new EphemeralDataProtectionProvider();

        await using (var db = new AuthDbContext(options, dp))
        {
            await db.Database.EnsureCreatedAsync();
            db.Users.Add(new ApplicationUser { Id = "u1", UserName = "u1", TaxCode = "0123456789" });
            await db.SaveChangesAsync();
        }

        await using (var db = new AuthDbContext(options, dp))
        {
            var raw = await db.Database.SqlQuery<string>($"SELECT \"TaxCode\" AS \"Value\" FROM \"AspNetUsers\"").SingleAsync();
            Assert.NotEqual("0123456789", raw);
            Assert.Equal("0123456789", (await db.Users.SingleAsync()).TaxCode);
        }
    }

    [Fact]
    public void Refresh_tokens_are_stored_as_sha256_hex()
    {
        var hash = TokenService.Hash("abc");
        Assert.Equal(64, hash.Length);
        Assert.Equal("BA7816BF8F01CFEA414140DE5DAE2223B00361A396177A9CB410FF61F20015AD", hash);
    }
}
