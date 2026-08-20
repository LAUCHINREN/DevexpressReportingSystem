using DevExpress.DataAccess.Json;
using DevExpress.XtraReports.UI;
using Reporting_System.Storage;

namespace Reporting_System.Reporting;

// Renders a stored REPX template against caller-supplied JSON, for the render
// API. Deliberately separate from CustomReportProvider: that class binds the
// template's own stored data source to give the Designer's Field List a live
// schema to work against, while this binds whatever JSON the API caller sent
// — a different job, so it doesn't share a code path.
public class ReportRenderService
{
    private readonly IReportFileStore _store;

    public ReportRenderService(IReportFileStore store)
    {
        _store = store;
    }

    public async Task<byte[]> RenderPdfAsync(string templateRelativePath, string json, CancellationToken ct = default)
    {
        var layoutBytes = await _store.ReadAllBytesAsync(templateRelativePath, ct);
        using var layoutStream = new MemoryStream(layoutBytes);

        using var report = new XtraReport();
        report.LoadLayoutFromXml(layoutStream);

        var dataSource = new JsonDataSource { JsonSource = new CustomJsonSource(json) };
        // Without Fill(), the data source's schema/rows never materialize, so
        // detail-band field bindings resolve to nothing — same requirement as
        // ReportGenerationService.LoadDataSourceAsync for the Designer's own preview.
        dataSource.Fill();
        report.DataSource = dataSource;

        using var output = new MemoryStream();
        report.ExportToPdf(output);
        return output.ToArray();
    }
}
