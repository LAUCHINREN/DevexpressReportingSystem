using DevExpress.DataAccess.Json;
using Reporting_System.Storage;

namespace Reporting_System.Reporting;

public class ReportGenerationService
{
    private readonly IReportFileStore _store;

    public ReportGenerationService(IReportFileStore store)
    {
        _store = store;
    }

    // Loads a data source's JSON straight from storage and builds a schema for it,
    // for callers (e.g. the Report Designer) that just need a live field list to
    // bind against.
    public async Task<JsonDataSource> LoadDataSourceAsync(string dataSourceRelativePath, CancellationToken ct = default)
    {
        var jsonText = await _store.ReadAllTextAsync(dataSourceRelativePath, ct);
        var ds = new JsonDataSource { JsonSource = new CustomJsonSource(jsonText) };
        ds.Fill();
        return ds;
    }
}
