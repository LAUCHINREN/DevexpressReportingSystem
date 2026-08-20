using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Reporting_System.Data;
using Reporting_System.Data.Entities;
using Reporting_System.Storage;

namespace Reporting_System.Controllers;

[Authorize(Roles = Roles.Admin)]
public class AdminController : Controller
{
    private readonly AppDbContext _db;
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly IReportFileStore _store;

    public AdminController(AppDbContext db, UserManager<ApplicationUser> userManager, IReportFileStore store)
    {
        _db = db;
        _userManager = userManager;
        _store = store;
    }

    public async Task<IActionResult> Index()
    {
        var companies = await _db.Companies
            .Include(c => c.Users)
            .OrderBy(c => c.Name)
            .ToListAsync();
        return View(companies);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> SetLimit(Guid companyId, int maxSubaccounts)
    {
        var company = await _db.Companies.FindAsync(companyId);
        if (company == null) return NotFound();

        if (maxSubaccounts < 0)
        {
            TempData["Error"] = "Max subaccounts can't be negative.";
            return RedirectToAction(nameof(Index));
        }

        company.MaxSubaccounts = maxSubaccounts;
        await _db.SaveChangesAsync();
        return RedirectToAction(nameof(Index));
    }

    // Removes a company entirely: every user (master + subaccounts), every
    // template/data source it owns, its API keys, and the underlying stored file bytes.
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteCompany(Guid companyId)
    {
        var company = await _db.Companies.Include(c => c.Users).FirstOrDefaultAsync(c => c.Id == companyId);
        if (company == null) return NotFound();

        var templates = await _db.Templates.Include(t => t.Versions)
            .Where(t => t.CompanyId == companyId).ToListAsync();
        var dataSources = await _db.DataSources.Where(d => d.CompanyId == companyId).ToListAsync();
        var apiKeys = await _db.ApiKeys.Where(k => k.CompanyId == companyId).ToListAsync();

        foreach (var version in templates.SelectMany(t => t.Versions))
            _store.Delete(version.FileRelativePath);
        foreach (var dataSource in dataSources)
            _store.Delete(dataSource.FileRelativePath);

        // Template.CurrentVersionId <-> TemplateVersion.TemplateId is a circular FK
        // reference, so both sides must be cleared before either row can be removed.
        foreach (var template in templates)
        {
            template.CurrentVersionId = null;
            template.DefaultDataSourceId = null;
        }
        await _db.SaveChangesAsync();

        _db.Templates.RemoveRange(templates);
        _db.DataSources.RemoveRange(dataSources);
        _db.ApiKeys.RemoveRange(apiKeys);
        await _db.SaveChangesAsync();

        foreach (var user in company.Users.ToList())
            await _userManager.DeleteAsync(user);

        _db.Companies.Remove(company);
        await _db.SaveChangesAsync();

        return RedirectToAction(nameof(Index));
    }

    public async Task<IActionResult> Users()
    {
        var users = await _db.Users
            .Include(u => u.Company)
            .OrderBy(u => u.Company!.Name).ThenBy(u => u.DisplayName)
            .ToListAsync();

        var roleByUserId = new Dictionary<Guid, string>();
        foreach (var user in users)
        {
            var roles = await _userManager.GetRolesAsync(user);
            roleByUserId[user.Id] = roles.FirstOrDefault() ?? "";
        }
        ViewBag.RoleByUserId = roleByUserId;

        return View(users);
    }

    // Only subaccounts can be removed individually here — removing a master
    // would leave its company without an owner, so that has to go through
    // DeleteCompany instead, which removes everything together.
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteUser(Guid userId)
    {
        var user = await _userManager.FindByIdAsync(userId.ToString());
        if (user == null) return NotFound();

        var roles = await _userManager.GetRolesAsync(user);
        if (!roles.Contains(Roles.CompanySubaccount))
        {
            TempData["Error"] = "Only subaccounts can be removed this way — delete the whole company to remove a master.";
            return RedirectToAction(nameof(Users));
        }

        await _userManager.DeleteAsync(user);
        return RedirectToAction(nameof(Users));
    }
}
