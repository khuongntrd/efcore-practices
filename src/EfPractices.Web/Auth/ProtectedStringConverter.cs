namespace EfPractices.Web.Auth;

using Microsoft.AspNetCore.DataProtection;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;

/// <summary>
/// Practice 50: transparent column encryption. Protect on write, Unprotect on read.
/// Trade-offs: you cannot query/filter/sort by the plaintext (ciphertext differs each time),
/// and losing the Data Protection keys means losing the data. Back up keys!
/// </summary>
public sealed class ProtectedStringConverter(IDataProtector protector)
    : ValueConverter<string?, string?>(
        plain => plain == null ? null : protector.Protect(plain),       // EF never passes null by default,
        cipher => cipher == null ? null : protector.Unprotect(cipher)); // but nullable types keep the compiler happy
