using Microsoft.EntityFrameworkCore;
using Reporting_System.Data;
using Reporting_System.Data.Entities;
using System.Text;

namespace Reporting_System.Storage;

// Stores REPX/JSON file bytes in the app database (Postgres/RDS) instead of on
// local or instance disk. Nothing above this layer needs to know that — every
// caller already only deals in relative-path keys via IReportFileStore.
public class DbReportFileStore : IReportFileStore
{
    private readonly AppDbContext _db;

    public DbReportFileStore(AppDbContext db)
    {
        _db = db;
    }

    // Not a real filesystem path — nothing in this codebase dereferences it,
    // it exists only for logging/diagnostics.
    public string GetFullPath(string relativePath) => $"db://{relativePath}";

    public bool Exists(string relativePath)
        => _db.StoredFiles.Any(f => f.RelativePath == relativePath);

    public async Task SaveAsync(string relativePath, Stream content, CancellationToken ct = default)
    {
        using var ms = new MemoryStream();
        await content.CopyToAsync(ms, ct);
        await SaveAsync(relativePath, ms.ToArray(), ct);
    }

    public async Task SaveAsync(string relativePath, byte[] content, CancellationToken ct = default)
    {
        var existing = await _db.StoredFiles.FirstOrDefaultAsync(f => f.RelativePath == relativePath, ct);
        if (existing != null)
        {
            existing.Content = content;
            existing.SizeBytes = content.LongLength;
            existing.UpdatedAt = DateTime.UtcNow;
        }
        else
        {
            _db.StoredFiles.Add(new StoredFile
            {
                RelativePath = relativePath,
                Content = content,
                SizeBytes = content.LongLength
            });
        }
        await _db.SaveChangesAsync(ct);
    }

    public Task SaveTextAsync(string relativePath, string content, CancellationToken ct = default)
        => SaveAsync(relativePath, Encoding.UTF8.GetBytes(content), ct);

    public async Task<byte[]> ReadAllBytesAsync(string relativePath, CancellationToken ct = default)
    {
        var file = await _db.StoredFiles.FirstOrDefaultAsync(f => f.RelativePath == relativePath, ct)
            ?? throw new FileNotFoundException($"No stored file for '{relativePath}'.");
        return file.Content;
    }

    public async Task<string> ReadAllTextAsync(string relativePath, CancellationToken ct = default)
        => Encoding.UTF8.GetString(await ReadAllBytesAsync(relativePath, ct));

    public void Delete(string relativePath)
    {
        var file = _db.StoredFiles.FirstOrDefault(f => f.RelativePath == relativePath);
        if (file == null) return;
        _db.StoredFiles.Remove(file);
        _db.SaveChanges();
    }
}
