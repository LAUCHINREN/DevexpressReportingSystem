using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Reporting_System.Data;
using Reporting_System.Data.Entities;

namespace Reporting_System.Controllers;

// Read-only view of the company's render history. Master-only, and scoped to
// the caller's own company — the audit trail of one tenant must never be
// visible to another.
[Authorize(Roles = Roles.CompanyMaster)]
public class ActivityController : Controller
{
    private const int PageSize = 100;

    private readonly AppDbContext _db;
    private readonly UserManager<ApplicationUser> _userManager;

    public ActivityController(AppDbContext db, UserManager<ApplicationUser> userManager)
    {
        _db = db;
        _userManager = userManager;
    }

    public async Task<IActionResult> Index()
    {
        var master = await _userManager.GetUserAsync(User);
        if (master?.CompanyId == null) return Forbid();

        var logs = await _db.RenderLogs
            .Where(l => l.CompanyId == master.CompanyId)
            .OrderByDescending(l => l.CreatedAt)
            .Take(PageSize)
            .ToListAsync();

        // Key names are resolved separately so a revoked-and-deleted key still
        // leaves its renders attributable.
        var keyNames = await _db.ApiKeys
            .Where(k => k.CompanyId == master.CompanyId)
            .ToDictionaryAsync(k => k.Id, k => k.Name);

        var since = DateTime.UtcNow.AddDays(-30);
        ViewBag.KeyNames = keyNames;
        ViewBag.TotalLast30Days = await _db.RenderLogs
            .CountAsync(l => l.CompanyId == master.CompanyId && l.CreatedAt >= since);
        ViewBag.FailedLast30Days = await _db.RenderLogs
            .CountAsync(l => l.CompanyId == master.CompanyId && l.CreatedAt >= since && !l.Succeeded);
        ViewBag.PageSize = PageSize;

        return View(logs);
    }
}
