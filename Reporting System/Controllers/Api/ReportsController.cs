using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.EntityFrameworkCore;
using Reporting_System.Data;
using Reporting_System.Data.Entities;
using Reporting_System.Reporting;
using Reporting_System.Security;
using System.Diagnostics;
using System.Security.Claims;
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

        // The API key's own id, put on the principal by ApiKeyAuthenticationHandler,
        // so a render can be attributed to the specific credential that produced it
        // rather than only to the company.
        Guid? apiKeyId = Guid.TryParse(User.FindFirst(ClaimTypes.NameIdentifier)?.Value, out var keyId)
            ? keyId
            : null;

        var startedAt = Stopwatch.GetTimestamp();
        byte[] pdfBytes;

        try
        {
            pdfBytes = await _render.RenderPdfAsync(template.CurrentVersion.FileRelativePath, request.Data.GetRawText());
        }
        catch (Exception ex)
        {
            var message = "Unable to render this report with the supplied data.";
            await RecordAsync(companyId.Value, template, apiKeyId, request.Format, false, ex.Message, 0, startedAt);
            return UnprocessableEntity(new { error = message, detail = ex.Message });
        }

        await RecordAsync(companyId.Value, template, apiKeyId, request.Format, true, null, pdfBytes.Length, startedAt);
        return File(pdfBytes, "application/pdf", $"{template.Name}.pdf");
    }

    private async Task RecordAsync(
        Guid companyId, Template template, Guid? apiKeyId,
        string format, bool succeeded, string? failureReason, int outputBytes, long startedAt)
    {
        _db.RenderLogs.Add(new RenderLog
        {
            CompanyId = companyId,
            TemplateId = template.Id,
            TemplateName = template.Name,
            ApiKeyId = apiKeyId,
            Format = format.ToLowerInvariant(),
            Succeeded = succeeded,
            // Truncated: an exception message is attacker-influenced text and
            // this column is read back into an HTML page.
            FailureReason = failureReason?.Length > 500 ? failureReason[..500] : failureReason,
            OutputBytes = outputBytes,
            DurationMs = (int)Stopwatch.GetElapsedTime(startedAt).TotalMilliseconds
        });

        await _db.SaveChangesAsync();
    }
}
