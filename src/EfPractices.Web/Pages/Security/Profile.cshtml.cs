namespace EfPractices.Web.Pages.Security;

using System.ComponentModel.DataAnnotations;
using EfPractices.Web.Auth;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;

/// <summary>
/// Practice 50: TaxCode is encrypted by a value converter using Data Protection.
/// Your code reads/writes plain text; the column holds ciphertext. Compare the two values below.
/// </summary>
public class ProfileModel(UserManager<ApplicationUser> users, AuthDbContext db) : PageModel
{
    [BindProperty, StringLength(100)] public string? DisplayName { get; set; }
    [BindProperty, RegularExpression(@"^\d{10}(\d{3})?$", ErrorMessage = "10 or 13 digits")] public string? TaxCode { get; set; }
    public string? RawColumnValue { get; private set; }

    public async Task OnGetAsync()
    {
        var user = (await users.GetUserAsync(User))!;
        DisplayName = user.DisplayName;
        TaxCode = user.TaxCode;                    // already decrypted by the converter
        RawColumnValue = await db.Database
            .SqlQuery<string?>($"SELECT \"TaxCode\" AS \"Value\" FROM \"AspNetUsers\" WHERE \"Id\" = {user.Id}")
            .SingleAsync();                        // raw SQL bypasses the converter => ciphertext
    }

    public async Task<IActionResult> OnPostAsync()
    {
        if (!ModelState.IsValid) return Page();
        var user = (await users.GetUserAsync(User))!;
        user.DisplayName = DisplayName;
        user.TaxCode = TaxCode;
        await users.UpdateAsync(user);             // UserManager -> AuthDbContext.SaveChanges -> converter encrypts
        TempData["Message"] = "Profile saved (tax code encrypted at rest).";
        return RedirectToPage();
    }
}
