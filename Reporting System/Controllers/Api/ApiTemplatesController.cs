using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.EntityFrameworkCore;
using Reporting_System.Data;
using Reporting_System.Security;
using Reporting_System.Storage;
using System.Text.Json;

namespace Reporting_System.Controllers.Api;

// Lets an API caller discover what it can render: which templates it owns,
// and — for a specific template — an example of the JSON shape it expects,
// taken directly from the template's own stored data source.
//
// Named ApiTemplatesController (not TemplatesController) specifically to avoid
// colliding with the MVC TemplatesController — ASP.NET Core's link generation
// resolves by controller name regardless of namespace, and having two
// same-named controllers broke the navbar's "Templates" link, sending it to
// this API route instead of the MVC page.
[ApiController]
[Route("api/v1/templates")]
[Authorize(AuthenticationSchemes = ApiKeyAuthenticationOptions.SchemeName)]
[EnableRateLimiting(RateLimitPolicies.Api)]
public class ApiTemplatesController : ControllerBase
{
    private readonly AppDbContext _db;
    private readonly CurrentUserContext _access;
    private readonly IReportFileStore _store;

    public ApiTemplatesController(AppDbContext db, CurrentUserContext access, IReportFileStore store)
    {
        _db = db;
        _access = access;
        _store = store;
    }

    [HttpGet]
    public async Task<IActionResult> Index()
    {
        var companyId = await _access.GetCompanyIdAsync();
        if (companyId == null) return Forbid();

        var templates = await _db.Templates
            .Where(t => t.CompanyId == companyId)
            .OrderBy(t => t.Name)
            .Select(t => new { t.Id, t.Name, t.Type, t.UpdatedAt })
            .ToListAsync();

        return Ok(templates);
    }

    [HttpGet("{id:guid}")]
    public async Task<IActionResult> Show(Guid id)
    {
        var companyId = await _access.GetCompanyIdAsync();
        if (companyId == null) return Forbid();

        // Not found and not-owned-by-this-company are indistinguishable on
        // purpose, same as GetOwnedTemplateAsync in the MVC TemplatesController.
        var template = await _db.Templates
            .Include(t => t.DefaultDataSource)
            .FirstOrDefaultAsync(t => t.Id == id && t.CompanyId == companyId);
        if (template == null) return NotFound();

        JsonElement? sampleData = null;
        if (template.DefaultDataSource != null)
        {
            var json = await _store.ReadAllTextAsync(template.DefaultDataSource.FileRelativePath);
            sampleData = JsonDocument.Parse(json).RootElement;
        }

        return Ok(new
        {
            template.Id,
            template.Name,
            template.Type,
            template.UpdatedAt,
            sampleData
        });
    }

    // Returns the render request already assembled — copy this whole response
    // and paste it as the whole body of POST /reports/{id}/render, no editing
    // required. Exists because manually trimming sampleData out of Show()'s
    // response into render's { format, data } shape is exactly the kind of
    // copy-paste task that goes wrong (mismatched braces, accidental
    // stringification) when done by hand.
    [HttpGet("{id:guid}/render-example")]
    public async Task<IActionResult> RenderExample(Guid id)
    {
        var companyId = await _access.GetCompanyIdAsync();
        if (companyId == null) return Forbid();

        var template = await _db.Templates
            .Include(t => t.DefaultDataSource)
            .FirstOrDefaultAsync(t => t.Id == id && t.CompanyId == companyId);
        if (template?.DefaultDataSource == null) return NotFound();

        var json = await _store.ReadAllTextAsync(template.DefaultDataSource.FileRelativePath);
        var sampleData = JsonDocument.Parse(json).RootElement;

        return Ok(new { format = "pdf", data = sampleData });
    }
}
