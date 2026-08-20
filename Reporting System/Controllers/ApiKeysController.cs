using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Reporting_System.Data;
using Reporting_System.Data.Entities;
using System.Security.Cryptography;
using System.Text;

namespace Reporting_System.Controllers;

// Lets a company's Master issue and revoke API keys for machine-to-machine
// access (the render API). The raw key is shown exactly once, at creation —
// only its SHA-256 hash and a display prefix are ever persisted, so it can't
// be recovered from the database even by us.
[Authorize(Roles = Roles.CompanyMaster)]
public class ApiKeysController : Controller
{
    private readonly AppDbContext _db;
    private readonly UserManager<ApplicationUser> _userManager;

    public ApiKeysController(AppDbContext db, UserManager<ApplicationUser> userManager)
    {
        _db = db;
        _userManager = userManager;
    }

    public async Task<IActionResult> Index()
    {
        var master = await _userManager.GetUserAsync(User);
        if (master?.CompanyId == null) return Forbid();

        var keys = await _db.ApiKeys
            .Where(k => k.CompanyId == master.CompanyId)
            .OrderByDescending(k => k.CreatedAt)
            .ToListAsync();

        return View(keys);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(string name)
    {
        var master = await _userManager.GetUserAsync(User);
        if (master?.CompanyId == null) return Forbid();

        if (string.IsNullOrWhiteSpace(name))
        {
            TempData["Error"] = "Give the key a name so you can tell it apart later.";
            return RedirectToAction(nameof(Index));
        }

        var (rawKey, prefix, hash) = GenerateKey();
        _db.ApiKeys.Add(new ApiKey
        {
            CompanyId = master.CompanyId.Value,
            Name = name.Trim(),
            Prefix = prefix,
            KeyHash = hash
        });
        await _db.SaveChangesAsync();

        // Only place the raw key ever exists outside this request.
        TempData["NewKey"] = rawKey;
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Revoke(Guid id)
    {
        var master = await _userManager.GetUserAsync(User);
        if (master?.CompanyId == null) return Forbid();

        var key = await _db.ApiKeys.FirstOrDefaultAsync(k => k.Id == id && k.CompanyId == master.CompanyId);
        if (key == null) return NotFound();

        key.RevokedAt = DateTime.UtcNow;
        await _db.SaveChangesAsync();
        return RedirectToAction(nameof(Index));
    }

    private static (string rawKey, string prefix, string hash) GenerateKey()
    {
        var randomPart = Convert.ToBase64String(RandomNumberGenerator.GetBytes(32))
            .Replace("+", "").Replace("/", "").Replace("=", "");
        var rawKey = $"rk_live_{randomPart}";
        var prefix = $"rk_live_{randomPart[..8]}";
        var hash = Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(rawKey)));
        return (rawKey, prefix, hash);
    }
}
