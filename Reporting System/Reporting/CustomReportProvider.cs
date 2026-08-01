using DevExpress.XtraReports.Services;
using DevExpress.XtraReports.UI;
using Microsoft.EntityFrameworkCore;
using Reporting_System.Data;
using Reporting_System.Storage;

namespace Reporting_System.Reporting;

// Resolves a DevExpress report object from a template id — never from session
// state or "newest file in a folder" — for the Report Designer.
public class CustomReportProvider : IReportProvider
{
    private readonly AppDbContext _db;
    private readonly IReportFileStore _store;
    private readonly ReportGenerationService _generation;

    public CustomReportProvider(AppDbContext db, IReportFileStore store, ReportGenerationService generation)
    {
        _db = db;
        _store = store;
        _generation = generation;
    }

    public XtraReport GetReport(string id, ReportProviderContext context)
    {
        var templateId = Guid.Parse(id);
        var template = _db.Templates
            .Include(t => t.CurrentVersion)
            .Include(t => t.DefaultDataSource)
            .FirstOrDefault(t => t.Id == templateId)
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
