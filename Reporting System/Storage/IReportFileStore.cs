namespace Reporting_System.Storage;

// All paths are relative to the storage root and always use '/' separators.
// Callers address files by explicit relative path (e.g. "templates/{id}/v{n}.repx"),
// never by "scan the folder for the newest file".
public interface IReportFileStore
{
    string GetFullPath(string relativePath);
    bool Exists(string relativePath);
    Task SaveAsync(string relativePath, Stream content, CancellationToken ct = default);
    Task SaveAsync(string relativePath, byte[] content, CancellationToken ct = default);
    Task SaveTextAsync(string relativePath, string content, CancellationToken ct = default);
    Task<byte[]> ReadAllBytesAsync(string relativePath, CancellationToken ct = default);
    Task<string> ReadAllTextAsync(string relativePath, CancellationToken ct = default);
    void Delete(string relativePath);
}
