using DevExpress.XtraReports.UI;
using DevExpress.XtraReports.Web.Extensions;
using Microsoft.EntityFrameworkCore;
using Reporting_System.Data;
using Reporting_System.Data.Entities;
using Reporting_System.Storage;

namespace Reporting_System.Reporting;

// Backs the Report Designer's own Save command. The "url" it receives is the
// template id the designer was opened with; saving always creates a new
// TemplateVersion rather than overwriting the previous file in place.
public class CustomReportStorageWebExtension : ReportStorageWebExtension
{
    private readonly AppDbContext _db;
    private readonly IReportFileStore _store;

    public CustomReportStorageWebExtension(AppDbContext db, IReportFileStore store)
    {
        _db = db;
        _store = store;
    }

    public override bool CanSetData(string url) => Guid.TryParse(url, out _);
    public override bool IsValidUrl(string url) => Guid.TryParse(url, out _);

    public override byte[] GetData(string url)
    {
        var id = Guid.Parse(url);
        var template = _db.Templates.Include(t => t.CurrentVersion).FirstOrDefault(t => t.Id == id)
            ?? throw new FileNotFoundException($"Template {id} not found.");

        if (template.CurrentVersion == null)
        {
            using var blankMs = new MemoryStream();
            new XtraReport().SaveLayoutToXml(blankMs);
            return blankMs.ToArray();
        }

        return _store.ReadAllBytesAsync(template.CurrentVersion.FileRelativePath).GetAwaiter().GetResult();
    }

    public override void SetData(XtraReport report, string url)
    {
        var id = Guid.Parse(url);
        var template = _db.Templates.FirstOrDefault(t => t.Id == id)
            ?? throw new FileNotFoundException($"Template {id} not found.");

        var nextVersion = (_db.TemplateVersions.Where(v => v.TemplateId == id)
            .Select(v => (int?)v.VersionNumber).Max() ?? 0) + 1;
        var relPath = $"templates/{id}/v{nextVersion}.repx";

        using (var ms = new MemoryStream())
        {
            report.SaveLayoutToXml(ms);
            _store.SaveAsync(relPath, ms.ToArray()).GetAwaiter().GetResult();
        }

        var version = new TemplateVersion
        {
            TemplateId = id,
            VersionNumber = nextVersion,
            FileRelativePath = relPath
        };
        _db.TemplateVersions.Add(version);
        template.CurrentVersionId = version.Id;
        template.UpdatedAt = DateTime.UtcNow;
        _db.SaveChanges();
    }

    public override string SetNewData(XtraReport report, string defaultUrl)
    {
        SetData(report, defaultUrl);
        return defaultUrl;
    }

    public override Dictionary<string, string> GetUrls()
        => _db.Templates.ToDictionary(t => t.Id.ToString(), t => t.Name);
}
