using DevExpress.XtraReports.Services;
using DevExpress.XtraReports.UI;
using Microsoft.EntityFrameworkCore;
using Reporting_System.Data;
using Reporting_System.Security;
using Reporting_System.Storage;

namespace Reporting_System.Reporting;

// Resolves a DevExpress report object from a template id — never from session
// state or "newest file in a folder" — for the Report Designer. The DevExpress
// client widgets call this directly via their own AJAX endpoints, bypassing our
// controller actions entirely, so the company-ownership check has to live here
// too — it's the one place every path into a report actually passes through.
public class CustomReportProvider : IReportProvider
{
    private readonly AppDbContext _db;
    private readonly IReportFileStore _store;
    private readonly ReportGenerationService _generation;
    private readonly CurrentUserContext _access;

    public CustomReportProvider(AppDbContext db, IReportFileStore store, ReportGenerationService generation, CurrentUserContext access)
    {
        _db = db;
        _store = store;
        _generation = generation;
        _access = access;
    }

    public XtraReport GetReport(string id, ReportProviderContext context)
    {
        var templateId = Guid.Parse(id);
        var companyId = _access.GetCompanyIdAsync().GetAwaiter().GetResult()
            ?? throw new InvalidOperationException("No company associated with the current user.");

        var template = _db.Templates
            .Include(t => t.CurrentVersion)
            .Include(t => t.DefaultDataSource)
            .FirstOrDefault(t => t.Id == templateId && t.CompanyId == companyId)
            ?? throw new InvalidOperationException($"Template {templateId} not found.");

        var report = new XtraReport();
        if (template.CurrentVersion != null)
        {
            var bytes = _store.ReadAllBytesAsync(template.CurrentVersion.FileRelativePath).GetAwaiter().GetResult();
            using var ms = new MemoryStream(bytes);
            report.LoadLayoutFromXml(ms);
        }

        // Attach the template's data source (if any) so the Designer's Field List
        // has a live schema to bind against while designing.
        if (template.DefaultDataSource != null)
        {
            report.DataSource = _generation.LoadDataSourceAsync(template.DefaultDataSource.FileRelativePath)
                .GetAwaiter().GetResult();
        }

        return report;
    }
}
