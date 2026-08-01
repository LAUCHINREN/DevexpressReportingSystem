namespace Reporting_System.Storage;

public class LocalReportFileStore : IReportFileStore
{
    private readonly string _root;

    public LocalReportFileStore(IConfiguration config, IWebHostEnvironment env)
    {
        var configured = config["Storage:Root"] ?? "App_Data/ReportServer";
        _root = Path.IsPathRooted(configured)
            ? configured
            : Path.Combine(env.ContentRootPath, configured);

        Directory.CreateDirectory(_root);
    }

    public string GetFullPath(string relativePath)
    {
        var normalized = relativePath.Replace('/', Path.DirectorySeparatorChar);
        return Path.Combine(_root, normalized);
    }

    public bool Exists(string relativePath) => File.Exists(GetFullPath(relativePath));

    public async Task SaveAsync(string relativePath, Stream content, CancellationToken ct = default)
    {
        var fullPath = GetFullPath(relativePath);
        Directory.CreateDirectory(Path.GetDirectoryName(fullPath)!);
        await using var fs = new FileStream(fullPath, FileMode.Create, FileAccess.Write);
        await content.CopyToAsync(fs, ct);
    }

    public async Task SaveAsync(string relativePath, byte[] content, CancellationToken ct = default)
    {
        var fullPath = GetFullPath(relativePath);
        Directory.CreateDirectory(Path.GetDirectoryName(fullPath)!);
        await File.WriteAllBytesAsync(fullPath, content, ct);
    }

    public Task SaveTextAsync(string relativePath, string content, CancellationToken ct = default)
    {
        var fullPath = GetFullPath(relativePath);
        Directory.CreateDirectory(Path.GetDirectoryName(fullPath)!);
        return File.WriteAllTextAsync(fullPath, content, ct);
    }

    public Task<byte[]> ReadAllBytesAsync(string relativePath, CancellationToken ct = default)
        => File.ReadAllBytesAsync(GetFullPath(relativePath), ct);

    public Task<string> ReadAllTextAsync(string relativePath, CancellationToken ct = default)
        => File.ReadAllTextAsync(GetFullPath(relativePath), ct);

    public void Delete(string relativePath)
    {
        var fullPath = GetFullPath(relativePath);
        if (File.Exists(fullPath)) File.Delete(fullPath);
    }
}
