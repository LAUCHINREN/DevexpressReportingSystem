using Microsoft.AspNetCore.Identity;
using Reporting_System.Data.Entities;

namespace Reporting_System.Security;

// Resolves the signed-in ApplicationUser + role once per request and centralizes
// the "Admin/CompanyMaster always have full access, CompanySubaccount only has
// what's explicitly granted" rule so it isn't repeated in every controller.
public class CurrentUserContext
{
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly IHttpContextAccessor _httpContextAccessor;
    private ApplicationUser? _user;
    private IList<string> _roles = new List<string>();
    private bool _loaded;

    public CurrentUserContext(UserManager<ApplicationUser> userManager, IHttpContextAccessor httpContextAccessor)
    {
        _userManager = userManager;
        _httpContextAccessor = httpContextAccessor;
    }

    private async Task EnsureLoadedAsync()
    {
        if (_loaded) return;
        var principal = _httpContextAccessor.HttpContext?.User;
        if (principal?.Identity?.IsAuthenticated == true)
        {
            _user = await _userManager.GetUserAsync(principal);
            if (_user != null) _roles = await _userManager.GetRolesAsync(_user);
        }
        _loaded = true;
    }

    public async Task<ApplicationUser?> GetUserAsync()
    {
        await EnsureLoadedAsync();
        return _user;
    }

    public async Task<Guid?> GetCompanyIdAsync()
    {
        await EnsureLoadedAsync();
        if (_user != null) return _user.CompanyId;

        // No signed-in user (e.g. an API-key-authenticated request) — fall
        // back to the company claim ApiKeyAuthenticationHandler issues.
        var claim = _httpContextAccessor.HttpContext?.User.FindFirst(ApiKeyAuthenticationHandler.CompanyIdClaimType);
        return claim != null && Guid.TryParse(claim.Value, out var companyId) ? companyId : null;
    }

    public async Task<bool> IsAdminAsync()
    {
        await EnsureLoadedAsync();
        return _roles.Contains(Roles.Admin);
    }

    public async Task<bool> IsMasterAsync()
    {
        await EnsureLoadedAsync();
        return _roles.Contains(Roles.CompanyMaster);
    }

    private async Task<bool> HasFullAccessAsync()
    {
        await EnsureLoadedAsync();
        return _roles.Contains(Roles.Admin) || _roles.Contains(Roles.CompanyMaster);
    }

    public async Task<bool> CanDesignAsync() => await HasFullAccessAsync() || (await GetUserAsync())?.CanDesign == true;
    public async Task<bool> CanPreviewAsync() => await HasFullAccessAsync() || (await GetUserAsync())?.CanPreview == true;

    // Export isn't its own permission — it's just an action available from the
    // Design/Preview screens, so anyone who can reach either can export from it.
    public async Task<bool> CanExportAsync() => await CanDesignAsync() || await CanPreviewAsync();
}
