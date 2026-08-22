using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Newtonsoft.Json.Linq;
using Reporting_System.Data;
using Reporting_System.Security;
using Reporting_System.Storage;

namespace Reporting_System.Controllers;

[Authorize]
public class DataSourcesController : Controller
{
    private readonly AppDbContext _db;
    private readonly IReportFileStore _store;
    private readonly CurrentUserContext _access;

    public DataSourcesController(AppDbContext db, IReportFileStore store, CurrentUserContext access)
    {
        _db = db;
        _store = store;
        _access = access;
    }

    public async Task<IActionResult> Index()
    {
        var companyId = await _access.GetCompanyIdAsync();
        if (companyId == null) return RedirectToAction("Index", "Admin");

        var items = await _db.DataSources
            .Where(d => d.CompanyId == companyId)
            .OrderByDescending(d => d.UpdatedAt)
            .ToListAsync();

        ViewBag.CanUpload = await _access.CanDesignAsync();
        ViewBag.CanDelete = await _access.CanDesignAsync();
        return View(items);
    }

    public async Task<IActionResult> Upload()
    {
        if (!await _access.CanDesignAsync()) return Forbid();
        return View();
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Upload(string name, IFormFile? file, string? rawJson)
    {
        if (!await _access.CanDesignAsync()) return Forbid();

        var companyId = await _access.GetCompanyIdAsync();
        if (companyId == null) return Forbid();

        string? jsonText = null;
        long suppliedBytes = file?.Length ?? rawJson?.Length ?? 0;

        if (ReportTemplateValidator.ValidateJsonSize(suppliedBytes) is string sizeError)
        {
            ModelState.AddModelError("", sizeError);
            return View();
        }

        if (file != null && file.Length > 0)
        {
            using var reader = new StreamReader(file.OpenReadStream());
            jsonText = await reader.ReadToEndAsync();
        }
        else if (!string.IsNullOrWhiteSpace(rawJson))
        {
            jsonText = rawJson;
        }

        if (string.IsNullOrWhiteSpace(name) || string.IsNullOrWhiteSpace(jsonText))
        {
            ModelState.AddModelError("", "Name and a JSON file (or pasted JSON) are required.");
            return View();
        }

        try
        {
            JToken.Parse(jsonText);
        }
        catch (Exception ex)
        {
            ModelState.AddModelError("", $"Not valid JSON: {ex.Message}");
            return View();
        }

        var dataSource = new Data.Entities.DataSource { CompanyId = companyId.Value, Name = name };
        var relPath = $"datasources/{dataSource.Id}.json";
        await _store.SaveTextAsync(relPath, jsonText);
        dataSource.FileRelativePath = relPath;

        _db.DataSources.Add(dataSource);
        await _db.SaveChangesAsync();

        return RedirectToAction(nameof(Index));
    }

    public async Task<IActionResult> Preview(Guid id)
    {
        var ds = await GetOwnedDataSourceAsync(id);
        if (ds == null) return NotFound();

        var jsonText = await _store.ReadAllTextAsync(ds.FileRelativePath);
        string pretty;
        try { pretty = JToken.Parse(jsonText).ToString(Newtonsoft.Json.Formatting.Indented); }
        catch { pretty = jsonText; }

        ViewBag.DataSource = ds;
        return View(model: pretty);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(Guid id)
    {
        if (!await _access.CanDesignAsync()) return Forbid();

        var ds = await GetOwnedDataSourceAsync(id);
        if (ds == null) return NotFound();

        var inUseByTemplate = await _db.Templates.AnyAsync(t => t.DefaultDataSourceId == id);
        if (inUseByTemplate)
        {
            TempData["Error"] = "Can't delete a data source that's used by a template.";
            return RedirectToAction(nameof(Index));
        }

        _store.Delete(ds.FileRelativePath);
        _db.DataSources.Remove(ds);
        await _db.SaveChangesAsync();
        return RedirectToAction(nameof(Index));
    }

    private async Task<Data.Entities.DataSource?> GetOwnedDataSourceAsync(Guid id)
    {
        var companyId = await _access.GetCompanyIdAsync();
        if (companyId == null) return null;
        return await _db.DataSources.FirstOrDefaultAsync(d => d.Id == id && d.CompanyId == companyId);
    }
}
