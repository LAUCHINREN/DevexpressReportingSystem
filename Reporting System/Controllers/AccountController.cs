using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Reporting_System.Data;
using Reporting_System.Data.Entities;
using Reporting_System.Security;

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
    [EnableRateLimiting(RateLimitPolicies.Credentials)]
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

    [Authorize]
    [HttpGet]
    public async Task<IActionResult> Profile()
    {
        var user = await _userManager.GetUserAsync(User);
        if (user == null) return NotFound();

        return View(user);
    }

    [Authorize]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> UpdateProfile(string displayName, string email, string currentPassword)
    {
        var user = await _userManager.GetUserAsync(User);
        if (user == null) return NotFound();

        if (string.IsNullOrWhiteSpace(displayName) || string.IsNullOrWhiteSpace(email))
        {
            TempData["Error"] = "Name and email are required.";
            return RedirectToAction(nameof(Profile));
        }

        if (string.IsNullOrWhiteSpace(currentPassword) || !await _userManager.CheckPasswordAsync(user, currentPassword))
        {
            TempData["Error"] = "Current password is incorrect.";
            return RedirectToAction(nameof(Profile));
        }

        user.DisplayName = displayName;

        if (!string.Equals(user.Email, email, StringComparison.OrdinalIgnoreCase))
        {
            var setEmailResult = await _userManager.SetEmailAsync(user, email);
            if (!setEmailResult.Succeeded)
            {
                TempData["Error"] = string.Join(" ", setEmailResult.Errors.Select(e => e.Description));
                return RedirectToAction(nameof(Profile));
            }

            var setUserNameResult = await _userManager.SetUserNameAsync(user, email);
            if (!setUserNameResult.Succeeded)
            {
                TempData["Error"] = string.Join(" ", setUserNameResult.Errors.Select(e => e.Description));
                return RedirectToAction(nameof(Profile));
            }
        }
        else
        {
            await _userManager.UpdateAsync(user);
        }

        await _signInManager.RefreshSignInAsync(user);
        TempData["Success"] = "Profile updated.";
        return RedirectToAction(nameof(Profile));
    }

    [Authorize]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ChangePassword(string currentPassword, string newPassword, string confirmNewPassword)
    {
        var user = await _userManager.GetUserAsync(User);
        if (user == null) return NotFound();

        if (string.IsNullOrWhiteSpace(currentPassword) || string.IsNullOrWhiteSpace(newPassword))
        {
            TempData["Error"] = "Current and new password are required.";
            return RedirectToAction(nameof(Profile));
        }

        if (newPassword != confirmNewPassword)
        {
            TempData["Error"] = "New passwords do not match.";
            return RedirectToAction(nameof(Profile));
        }

        var result = await _userManager.ChangePasswordAsync(user, currentPassword, newPassword);
        if (!result.Succeeded)
        {
            TempData["Error"] = string.Join(" ", result.Errors.Select(e => e.Description));
            return RedirectToAction(nameof(Profile));
        }

        await _signInManager.RefreshSignInAsync(user);
        TempData["Success"] = "Password changed.";
        return RedirectToAction(nameof(Profile));
    }

    [HttpGet]
    public IActionResult Login(string? returnUrl = null)
    {
        ViewBag.ReturnUrl = returnUrl;
        return View();
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [EnableRateLimiting(RateLimitPolicies.Credentials)]
    public async Task<IActionResult> Login(string email, string password, string? returnUrl = null)
    {
        // lockoutOnFailure counts failed attempts and locks the account per the
        // Lockout options in Program.cs — without it, passwords can be guessed
        // at unlimited speed.
        var result = await _signInManager.PasswordSignInAsync(email, password, isPersistent: false, lockoutOnFailure: true);

        if (result.IsLockedOut)
        {
            ModelState.AddModelError("", "This account is temporarily locked after too many failed sign-in attempts. Try again in a few minutes.");
            ViewBag.ReturnUrl = returnUrl;
            return View();
        }

        if (!result.Succeeded)
        {
            // Deliberately identical for a wrong password and an unknown email —
            // a distinguishable message would let an attacker enumerate accounts.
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
