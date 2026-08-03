using DevExpress.XtraReports.UI;
using DevExpress.XtraReports.Web.Extensions;
using Microsoft.EntityFrameworkCore;
using Reporting_System.Data;
using Reporting_System.Data.Entities;
using Reporting_System.Security;
using Reporting_System.Storage;

namespace Reporting_System.Reporting;

// Backs the Report Designer's own Save command. The "url" it receives is the
// template id the designer was opened with; saving always creates a new
// TemplateVersion rather than overwriting the previous file in place.
// Same as CustomReportProvider: the DevExpress client widget calls this
// directly, bypassing our controllers, so company ownership is checked here.
public class CustomReportStorageWebExtension : ReportStorageWebExtension
{
    private readonly AppDbContext _db;
    private readonly IReportFileStore _store;
    private readonly CurrentUserContext _access;

    public CustomReportStorageWebExtension(AppDbContext db, IReportFileStore store, CurrentUserContext access)
    {
        _db = db;
        _store = store;
        _access = access;
    }

    public override bool CanSetData(string url) => Guid.TryParse(url, out _);
    public override bool IsValidUrl(string url) => Guid.TryParse(url, out _);

    public override byte[] GetData(string url)
    {
        var template = FindOwnedTemplate(Guid.Parse(url))
            ?? throw new FileNotFoundException($"Template {url} not found.");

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
        var template = FindOwnedTemplate(id)
            ?? throw new FileNotFoundException($"Template {url} not found.");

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
    {
        var companyId = _access.GetCompanyIdAsync().GetAwaiter().GetResult();
        if (companyId == null) return new Dictionary<string, string>();

        return _db.Templates
            .Where(t => t.CompanyId == companyId)
            .ToDictionary(t => t.Id.ToString(), t => t.Name);
    }

    private Template? FindOwnedTemplate(Guid id)
    {
        var companyId = _access.GetCompanyIdAsync().GetAwaiter().GetResult();
        if (companyId == null) return null;
        return _db.Templates.Include(t => t.CurrentVersion).FirstOrDefault(t => t.Id == id && t.CompanyId == companyId);
    }
}
