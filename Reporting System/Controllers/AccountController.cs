using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Reporting_System.Data;
using Reporting_System.Data.Entities;

namespace Reporting_System.Controllers;

public class AccountController : Controller
{
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly SignInManager<ApplicationUser> _signInManager;
    private readonly AppDbContext _db;

    public AccountController(UserManager<ApplicationUser> userManager, SignInManager<ApplicationUser> signInManager, AppDbContext db)
    {
        _userManager = userManager;
        _signInManager = signInManager;
        _db = db;
    }

    [HttpGet]
    public IActionResult Register() => View();

    // Self-service registration always creates a new Company + its Master account.
    // Subaccounts are never self-registered — only a master can create those.
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Register(string companyName, string displayName, string email, string password, string confirmPassword)
    {
        if (string.IsNullOrWhiteSpace(companyName))
            ModelState.AddModelError("", "Company name is required.");
        if (string.IsNullOrWhiteSpace(displayName))
            ModelState.AddModelError("", "Your name is required.");
        if (string.IsNullOrWhiteSpace(email))
            ModelState.AddModelError("", "Email is required.");
        if (string.IsNullOrWhiteSpace(password))
            ModelState.AddModelError("", "Password is required.");
        else if (password != confirmPassword)
            ModelState.AddModelError("", "Passwords do not match.");

        if (!ModelState.IsValid) return View();

        var company = new Company { Name = companyName };
        _db.Companies.Add(company);
        await _db.SaveChangesAsync();

        var user = new ApplicationUser
        {
            UserName = email,
            Email = email,
            DisplayName = displayName,
            CompanyId = company.Id
        };

        var result = await _userManager.CreateAsync(user, password);
        if (!result.Succeeded)
        {
            _db.Companies.Remove(company);
            await _db.SaveChangesAsync();

            foreach (var error in result.Errors)
                ModelState.AddModelError("", error.Description);
            return View();
        }

        await _userManager.AddToRoleAsync(user, Roles.CompanyMaster);
        await _signInManager.SignInAsync(user, isPersistent: false);

        return RedirectToAction("Index", "Templates");
    }

    [HttpGet]
    public IActionResult Login(string? returnUrl = null)
    {
        ViewBag.ReturnUrl = returnUrl;
        return View();
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Login(string email, string password, string? returnUrl = null)
    {
        var result = await _signInManager.PasswordSignInAsync(email, password, isPersistent: false, lockoutOnFailure: false);
        if (!result.Succeeded)
        {
            ModelState.AddModelError("", "Invalid email or password.");
            ViewBag.ReturnUrl = returnUrl;
            return View();
        }

        if (!string.IsNullOrEmpty(returnUrl) && Url.IsLocalUrl(returnUrl))
            return Redirect(returnUrl);

        return RedirectToAction("Index", "Templates");
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Logout()
    {
        await _signInManager.SignOutAsync();
        return RedirectToAction(nameof(Login));
    }

    public IActionResult AccessDenied() => View();
}
