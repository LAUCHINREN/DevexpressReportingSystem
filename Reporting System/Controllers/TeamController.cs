using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Reporting_System.Data;
using Reporting_System.Data.Entities;

namespace Reporting_System.Controllers;

// Lets a company's Master create/manage its subaccounts. New subaccounts start
// with Preview enabled (which also grants Export — see CurrentUserContext);
// Design (which also covers uploading templates/data sources) has to be
// granted explicitly.
[Authorize(Roles = Roles.CompanyMaster)]
public class TeamController : Controller
{
    private readonly AppDbContext _db;
    private readonly UserManager<ApplicationUser> _userManager;

    public TeamController(AppDbContext db, UserManager<ApplicationUser> userManager)
    {
        _db = db;
        _userManager = userManager;
    }

    public async Task<IActionResult> Index()
    {
        var master = await _userManager.GetUserAsync(User);
        if (master?.CompanyId == null) return Forbid();

        var company = await _db.Companies.FindAsync(master.CompanyId.Value);
        var subaccounts = await _db.Users
            .Where(u => u.CompanyId == master.CompanyId && u.Id != master.Id)
            .OrderBy(u => u.DisplayName)
            .ToListAsync();

        ViewBag.Company = company;
        ViewBag.CanCreateMore = subaccounts.Count < company!.MaxSubaccounts;
        return View(subaccounts);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> CreateSubaccount(string displayName, string email, string password, string confirmPassword)
    {
        var master = await _userManager.GetUserAsync(User);
        if (master?.CompanyId == null) return Forbid();

        var company = await _db.Companies.FindAsync(master.CompanyId.Value);
        var currentCount = await _db.Users.CountAsync(u => u.CompanyId == company!.Id && u.Id != master.Id);

        if (currentCount >= company!.MaxSubaccounts)
        {
            TempData["Error"] = $"Subaccount limit reached ({company.MaxSubaccounts}). Ask the admin to raise your company's limit.";
            return RedirectToAction(nameof(Index));
        }

        if (string.IsNullOrWhiteSpace(displayName) || string.IsNullOrWhiteSpace(email) || string.IsNullOrWhiteSpace(password))
        {
            TempData["Error"] = "Name, email, and password are all required.";
            return RedirectToAction(nameof(Index));
        }

        if (password != confirmPassword)
        {
            TempData["Error"] = "Passwords do not match.";
            return RedirectToAction(nameof(Index));
        }

        var subaccount = new ApplicationUser
        {
            UserName = email,
            Email = email,
            DisplayName = displayName,
            CompanyId = company.Id,
            // New subaccounts can preview (and therefore export) out of the box;
            // Design must be granted explicitly.
            CanPreview = true
        };

        var result = await _userManager.CreateAsync(subaccount, password);
        if (!result.Succeeded)
        {
            TempData["Error"] = string.Join(" ", result.Errors.Select(e => e.Description));
            return RedirectToAction(nameof(Index));
        }

        await _userManager.AddToRoleAsync(subaccount, Roles.CompanySubaccount);
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> UpdatePermissions(
        Guid userId, bool canDesign, bool canPreview)
    {
        var master = await _userManager.GetUserAsync(User);
        if (master?.CompanyId == null) return Forbid();

        var subaccount = await _db.Users.FirstOrDefaultAsync(u => u.Id == userId && u.CompanyId == master.CompanyId);
        if (subaccount == null) return NotFound();

        subaccount.CanDesign = canDesign;
        subaccount.CanPreview = canPreview;
        await _db.SaveChangesAsync();

        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteSubaccount(Guid userId)
    {
        var master = await _userManager.GetUserAsync(User);
        if (master?.CompanyId == null) return Forbid();

        var subaccount = await _db.Users.FirstOrDefaultAsync(u => u.Id == userId && u.CompanyId == master.CompanyId);
        if (subaccount == null) return NotFound();

        await _userManager.DeleteAsync(subaccount);
        return RedirectToAction(nameof(Index));
    }
}
