using DevExpress.XtraPrinting;
using DevExpress.XtraReports.Services;
using DevExpress.XtraReports.UI;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Newtonsoft.Json.Linq;
using Reporting_System.Data;
using Reporting_System.Data.Entities;
using Reporting_System.Storage;
using System.Text;

namespace Reporting_System.Controllers;

public class TemplatesController : Controller
{
    private readonly AppDbContext _db;
    private readonly IReportFileStore _store;

    public TemplatesController(AppDbContext db, IReportFileStore store)
    {
        _db = db;
        _store = store;
    }

    public async Task<IActionResult> Index()
    {
        var templates = await _db.Templates
            .Include(t => t.Versions)
            .Include(t => t.DefaultDataSource)
            .OrderByDescending(t => t.UpdatedAt)
            .ToListAsync();
        return View(templates);
    }

    public IActionResult New() => View();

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
        bool isUpload = mode == "upload";

        if (string.IsNullOrWhiteSpace(name))
            ModelState.AddModelError("", "Name is required.");
        if (isUpload && (repxFile == null || repxFile.Length == 0))
            ModelState.AddModelError("", "Please choose a .repx file to upload, or switch to Create Blank.");

        string? jsonText = null;
        if (jsonFile != null && jsonFile.Length > 0)
        {
            using var reader = new StreamReader(jsonFile.OpenReadStream());
            jsonText = await reader.ReadToEndAsync();
        }
        else if (!string.IsNullOrWhiteSpace(rawJson))
        {
            jsonText = rawJson;
        }

        if (string.IsNullOrWhiteSpace(jsonText))
        {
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

    public async Task<IActionResult> Designer(
        Guid id,
        [FromServices] DevExpress.XtraReports.Web.ReportDesigner.Services.IReportDesignerModelBuilder modelBuilder)
    {
        var template = await _db.Templates.FindAsync(id);
        if (template == null) return NotFound();

        ViewBag.TemplateId = id;
        ViewBag.TemplateName = template.Name;
        var model = modelBuilder.Report(id.ToString()).BuildModel();
        return View(model);
    }

    public async Task<IActionResult> Preview(Guid id)
    {
        var template = await _db.Templates.FindAsync(id);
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

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Export(Guid id, string format, [FromServices] IReportProvider reportProvider)
    {
        var template = await _db.Templates.FindAsync(id);
        if (template == null) return NotFound();

        var report = reportProvider.GetReport(id.ToString(), null!);
        report.CreateDocument();

        using var ms = new MemoryStream();
        if (string.Equals(format, "csv", StringComparison.OrdinalIgnoreCase))
        {
            report.ExportToCsv(ms, new CsvExportOptions(",", Encoding.UTF8, TextExportMode.Text));
            return File(ms.ToArray(), "text/csv", $"{template.Name}.csv");
        }

        report.ExportToPdf(ms);
        return File(ms.ToArray(), "application/pdf", $"{template.Name}.pdf");
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(Guid id)
    {
        var template = await _db.Templates.FindAsync(id);
        if (template == null) return NotFound();

        _db.Templates.Remove(template);
        await _db.SaveChangesAsync();
        return RedirectToAction(nameof(Index));
    }
}
