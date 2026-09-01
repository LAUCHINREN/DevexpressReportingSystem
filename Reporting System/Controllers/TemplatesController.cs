using DevExpress.XtraReports.UI;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Newtonsoft.Json.Linq;
using Reporting_System.Data;
using Reporting_System.Data.Entities;
using Reporting_System.Security;
using Reporting_System.Storage;

namespace Reporting_System.Controllers;

[Authorize]
public class TemplatesController : Controller
{
    private readonly AppDbContext _db;
    private readonly IReportFileStore _store;
    private readonly CurrentUserContext _access;

    public TemplatesController(AppDbContext db, IReportFileStore store, CurrentUserContext access)
    {
        _db = db;
        _store = store;
        _access = access;
    }

    public async Task<IActionResult> Index()
    {
        var companyId = await _access.GetCompanyIdAsync();
        if (companyId == null) return RedirectToAction("Index", "Admin");

        var templates = await _db.Templates
            .Where(t => t.CompanyId == companyId)
            .Include(t => t.Versions)
            .Include(t => t.DefaultDataSource)
            .OrderByDescending(t => t.UpdatedAt)
            .ToListAsync();

        ViewBag.CanDesign = await _access.CanDesignAsync();
        ViewBag.CanPreview = await _access.CanPreviewAsync();
        ViewBag.CanDelete = await _access.CanDesignAsync();

        // For the "change data source" dropdown on each row — every data source
        // the company owns, not just the one a template started with.
        ViewBag.DataSources = await _db.DataSources
            .Where(d => d.CompanyId == companyId)
            .OrderBy(d => d.Name)
            .ToListAsync();

        return View(templates);
    }

    public async Task<IActionResult> New()
    {
        if (!await _access.CanDesignAsync()) return Forbid();
        return View();
    }

    // Creates a template (blank layout or an uploaded .repx) together with the
    // JSON data source it should be designed against — both are required so the
    // Designer that opens next always has a live field schema to bind to.
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(
        string name,
        TemplateType type,
        string mode,
        IFormFile? repxFile,
        string? dataSourceName,
        IFormFile? jsonFile,
        string? rawJson)
    {
        if (!await _access.CanDesignAsync()) return Forbid();

        var companyId = await _access.GetCompanyIdAsync();
        if (companyId == null) return Forbid();

        bool isUpload = mode == "upload";

        if (string.IsNullOrWhiteSpace(name))
            ModelState.AddModelError("", "Name is required.");
        if (isUpload && (repxFile == null || repxFile.Length == 0))
            ModelState.AddModelError("", "Please choose a .repx file to upload, or switch to Create Blank.");
        else if (isUpload && ReportTemplateValidator.ValidateRepx(repxFile!) is string repxError)
            ModelState.AddModelError("", repxError);

        string? jsonText = null;
        // Tracks a data source that was supplied but rejected, so the "required"
        // message below doesn't also fire and contradict the real reason.
        bool jsonRejected = false;

        if (jsonFile != null && jsonFile.Length > 0)
        {
            if (ReportTemplateValidator.ValidateJsonSize(jsonFile.Length) is string sizeError)
            {
                ModelState.AddModelError("", sizeError);
                jsonRejected = true;
            }
            else
            {
                using var reader = new StreamReader(jsonFile.OpenReadStream());
                jsonText = await reader.ReadToEndAsync();
            }
        }
        else if (!string.IsNullOrWhiteSpace(rawJson))
        {
            if (ReportTemplateValidator.ValidateJsonSize(rawJson.Length) is string sizeError)
            {
                ModelState.AddModelError("", sizeError);
                jsonRejected = true;
            }
            else
            {
                jsonText = rawJson;
            }
        }

        if (string.IsNullOrWhiteSpace(jsonText))
        {
            if (!jsonRejected)
                ModelState.AddModelError("", "A JSON data source (file or pasted) is required.");
        }
        else
        {
            try { JToken.Parse(jsonText); }
            catch (Exception ex) { ModelState.AddModelError("", $"Data source is not valid JSON: {ex.Message}"); }
        }

        if (!ModelState.IsValid) return View(nameof(New));

        // Data source first
        var dataSource = new Data.Entities.DataSource
        {
            CompanyId = companyId.Value,
            Name = string.IsNullOrWhiteSpace(dataSourceName) ? $"{name} Data" : dataSourceName
        };
        var dsRelPath = $"datasources/{dataSource.Id}.json";
        await _store.SaveTextAsync(dsRelPath, jsonText!);
        dataSource.FileRelativePath = dsRelPath;
        _db.DataSources.Add(dataSource);
        await _db.SaveChangesAsync();

        // Template + its first version
        var template = new Template
        {
            CompanyId = companyId.Value,
            Name = name,
            Type = type,
            Origin = isUpload ? TemplateOrigin.Uploaded : TemplateOrigin.Created,
            DefaultDataSourceId = dataSource.Id
        };
        _db.Templates.Add(template);
        await _db.SaveChangesAsync();

        var relPath = $"templates/{template.Id}/v1.repx";
        if (isUpload)
        {
            using var stream = repxFile!.OpenReadStream();
            await _store.SaveAsync(relPath, stream);
        }
        else
        {
            using var ms = new MemoryStream();
            using var blank = new XtraReport();
            blank.Bands.Add(new DetailBand());
            blank.SaveLayoutToXml(ms);
            await _store.SaveAsync(relPath, ms.ToArray());
        }

        var version = new TemplateVersion { TemplateId = template.Id, VersionNumber = 1, FileRelativePath = relPath };
        _db.TemplateVersions.Add(version);
        await _db.SaveChangesAsync();

        template.CurrentVersionId = version.Id;
        await _db.SaveChangesAsync();

        return RedirectToAction(nameof(Designer), new { id = template.Id });
    }

    // Rebinds a template to a different data source already uploaded to the
    // company — e.g. after a template was created against a one-off sample and
    // now needs to point at the real feed. Both the template and the data
    // source are re-filtered by CompanyId, not just fetched by id, so neither
    // a foreign template nor a foreign data source can be named here.
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ChangeDataSource(Guid id, Guid dataSourceId)
    {
        if (!await _access.CanDesignAsync()) return Forbid();

        var companyId = await _access.GetCompanyIdAsync();
        if (companyId == null) return Forbid();

        var template = await _db.Templates.FirstOrDefaultAsync(t => t.Id == id && t.CompanyId == companyId);
        if (template == null) return NotFound();

        var dataSource = await _db.DataSources.FirstOrDefaultAsync(d => d.Id == dataSourceId && d.CompanyId == companyId);
        if (dataSource == null) return NotFound();

        template.DefaultDataSourceId = dataSource.Id;
        template.UpdatedAt = DateTime.UtcNow;
        await _db.SaveChangesAsync();

        TempData["Success"] = $"\"{template.Name}\" now uses \"{dataSource.Name}\" as its data source.";
        return RedirectToAction(nameof(Index));
    }

    public async Task<IActionResult> Designer(
        Guid id,
        [FromServices] DevExpress.XtraReports.Web.ReportDesigner.Services.IReportDesignerModelBuilder modelBuilder)
    {
        if (!await _access.CanDesignAsync()) return Forbid();

        var template = await GetOwnedTemplateAsync(id);
        if (template == null) return NotFound();

        ViewBag.TemplateId = id;
        ViewBag.TemplateName = template.Name;
        var model = modelBuilder.Report(id.ToString()).BuildModel();
        return View(model);
    }

    public async Task<IActionResult> Preview(Guid id)
    {
        if (!await _access.CanPreviewAsync()) return Forbid();

        var template = await GetOwnedTemplateAsync(id);
        if (template == null) return NotFound();

        if (template.CurrentVersionId == null)
        {
            TempData["Error"] = "This template has no saved design yet.";
            return RedirectToAction(nameof(Index));
        }

        ViewBag.TemplateId = id;
        ViewBag.TemplateName = template.Name;
        return View();
    }

    // Hands back the stored .repx layout itself, so a design can be taken into
    // the desktop Report Designer, kept as a backup, or moved to another system.
    // Gated on Design rather than Preview: the layout is the source artifact,
    // and someone granted only Preview should not be able to take a copy of it.
    public async Task<IActionResult> Download(Guid id)
    {
        if (!await _access.CanDesignAsync()) return Forbid();

        var companyId = await _access.GetCompanyIdAsync();
        if (companyId == null) return NotFound();

        // Loaded with CurrentVersion here rather than through GetOwnedTemplateAsync,
        // which doesn't include it — every other caller would pay for the join.
        var template = await _db.Templates
            .Include(t => t.CurrentVersion)
            .FirstOrDefaultAsync(t => t.Id == id && t.CompanyId == companyId);
        if (template == null) return NotFound();

        if (template.CurrentVersion == null)
        {
            TempData["Error"] = "This template has no saved design yet, so there's nothing to download.";
            return RedirectToAction(nameof(Index));
        }

        byte[] bytes;
        try
        {
            bytes = await _store.ReadAllBytesAsync(template.CurrentVersion.FileRelativePath);
        }
        catch (FileNotFoundException)
        {
            TempData["Error"] = "The stored layout file for this template is missing.";
            return RedirectToAction(nameof(Index));
        }

        return File(bytes, "application/octet-stream", $"{SafeFileName(template.Name)}.repx");
    }

    // Template names are free text, so they can carry path separators or
    // characters that break the Content-Disposition header.
    private static string SafeFileName(string name)
    {
        var cleaned = new string(name.Select(c => Path.GetInvalidFileNameChars().Contains(c) ? '_' : c).ToArray()).Trim();
        return string.IsNullOrWhiteSpace(cleaned) ? "template" : cleaned;
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(Guid id)
    {
        if (!await _access.CanDesignAsync()) return Forbid();

        var companyId = await _access.GetCompanyIdAsync();
        if (companyId == null) return NotFound();

        var template = await _db.Templates.Include(t => t.Versions)
            .FirstOrDefaultAsync(t => t.Id == id && t.CompanyId == companyId);
        if (template == null) return NotFound();

        foreach (var version in template.Versions)
            _store.Delete(version.FileRelativePath);

        // Template.CurrentVersionId <-> TemplateVersion.TemplateId is a circular FK
        // reference, so both sides must be cleared before either row can be removed.
        template.CurrentVersionId = null;
        await _db.SaveChangesAsync();

        _db.Templates.Remove(template);
        await _db.SaveChangesAsync();
        return RedirectToAction(nameof(Index));
    }

    // Loads a template only if it belongs to the current user's company —
    // returns null both when it doesn't exist and when it belongs to someone
    // else's company, so callers can't distinguish the two (NotFound either way).
    private async Task<Template?> GetOwnedTemplateAsync(Guid id)
    {
        var companyId = await _access.GetCompanyIdAsync();
        if (companyId == null) return null;
        return await _db.Templates.FirstOrDefaultAsync(t => t.Id == id && t.CompanyId == companyId);
    }
}
