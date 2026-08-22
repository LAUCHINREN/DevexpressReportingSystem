using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.EntityFrameworkCore;
using Reporting_System.Data;
using Reporting_System.Reporting;
using Reporting_System.Security;
using System.Text.Json;

namespace Reporting_System.Controllers.Api;

public class RenderRequest
{
    public string Format { get; set; } = "pdf";
    public JsonElement Data { get; set; }
}

// The render API: an external system sends its own data as JSON, gets back a
// designed PDF built from a template it owns. Authenticated by API key, not
// the login cookie — CurrentUserContext resolves the company from the key's
// claim the same way it resolves it from a signed-in user.
[ApiController]
[Route("api/v1/reports")]
[Authorize(AuthenticationSchemes = ApiKeyAuthenticationOptions.SchemeName)]
[EnableRateLimiting(RateLimitPolicies.Api)]
public class ReportsController : ControllerBase
{
    private readonly AppDbContext _db;
    private readonly CurrentUserContext _access;
    private readonly ReportRenderService _render;

    public ReportsController(AppDbContext db, CurrentUserContext access, ReportRenderService render)
    {
        _db = db;
        _access = access;
        _render = render;
    }

    [HttpPost("{id:guid}/render")]
    public async Task<IActionResult> Render(Guid id, [FromBody] RenderRequest request)
    {
        var companyId = await _access.GetCompanyIdAsync();
        if (companyId == null) return Forbid();

        if (!string.Equals(request.Format, "pdf", StringComparison.OrdinalIgnoreCase))
            return BadRequest(new { error = "Only \"pdf\" is currently supported for format." });

        if (request.Data.ValueKind is JsonValueKind.Undefined or JsonValueKind.Null)
            return BadRequest(new { error = "\"data\" is required." });

        // Not found and not-owned-by-this-company are indistinguishable on
        // purpose, same as GetOwnedTemplateAsync in TemplatesController.
        var template = await _db.Templates
            .Include(t => t.CurrentVersion)
            .FirstOrDefaultAsync(t => t.Id == id && t.CompanyId == companyId);
        if (template?.CurrentVersion == null) return NotFound();

        byte[] pdfBytes;
        try
        {
            pdfBytes = await _render.RenderPdfAsync(template.CurrentVersion.FileRelativePath, request.Data.GetRawText());
        }
        catch (Exception ex)
        {
            return UnprocessableEntity(new { error = "Unable to render this report with the supplied data.", detail = ex.Message });
        }

        return File(pdfBytes, "application/pdf", $"{template.Name}.pdf");
    }
}
