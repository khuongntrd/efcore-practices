namespace EfPractices.Web.Pages.Admin;

using EfPractices.Data;
using EfPractices.Domain.Entities;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;

/// <summary>Practice 40: rows written by AuditTrailInterceptor, with the web user's name (HttpCurrentUser).</summary>
public class AuditLogModel(AppDbContext db) : PageModel
{
    public IReadOnlyList<AuditLog> Logs { get; private set; } = [];
    public async Task OnGetAsync() => Logs = await db.AuditLogs.AsNoTracking().OrderByDescending(l => l.Id).Take(100).ToListAsync();
}
