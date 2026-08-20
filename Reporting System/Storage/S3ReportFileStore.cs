using Amazon.S3;
using Amazon.S3.Model;
using Microsoft.Extensions.Options;

namespace Reporting_System.Storage;

public class S3StorageOptions
{
    public string BucketName { get; set; } = "";
}

// Stores REPX/JSON file bytes in S3 instead of the app database. Nothing above
// this layer needs to know that — every caller already only deals in
// relative-path keys via IReportFileStore. The relative path is used directly
// as the S3 object key, so the DB schema (FileRelativePath columns) is
// completely unaffected by this swap.
public class S3ReportFileStore : IReportFileStore
{
    private readonly IAmazonS3 _s3;
    private readonly string _bucketName;

    public S3ReportFileStore(IAmazonS3 s3, IOptions<S3StorageOptions> options)
    {
        _s3 = s3;
        _bucketName = options.Value.BucketName;
    }

    public string GetFullPath(string relativePath) => $"s3://{_bucketName}/{relativePath}";

    public bool Exists(string relativePath)
    {
        try
        {
            _s3.GetObjectMetadataAsync(_bucketName, relativePath).GetAwaiter().GetResult();
            return true;
        }
        catch (AmazonS3Exception ex) when (ex.StatusCode == System.Net.HttpStatusCode.NotFound)
        {
            return false;
        }
    }

    public async Task SaveAsync(string relativePath, Stream content, CancellationToken ct = default)
    {
        await _s3.PutObjectAsync(new PutObjectRequest
        {
            BucketName = _bucketName,
            Key = relativePath,
            InputStream = content
        }, ct);
    }

    public async Task SaveAsync(string relativePath, byte[] content, CancellationToken ct = default)
    {
        using var ms = new MemoryStream(content);
        await SaveAsync(relativePath, ms, ct);
    }

    public Task SaveTextAsync(string relativePath, string content, CancellationToken ct = default)
        => SaveAsync(relativePath, System.Text.Encoding.UTF8.GetBytes(content), ct);

    public async Task<byte[]> ReadAllBytesAsync(string relativePath, CancellationToken ct = default)
    {
        try
        {
            using var response = await _s3.GetObjectAsync(_bucketName, relativePath, ct);
            using var ms = new MemoryStream();
            await response.ResponseStream.CopyToAsync(ms, ct);
            return ms.ToArray();
        }
        catch (AmazonS3Exception ex) when (ex.StatusCode == System.Net.HttpStatusCode.NotFound)
        {
            throw new FileNotFoundException($"No stored file for '{relativePath}'.");
        }
    }

    public async Task<string> ReadAllTextAsync(string relativePath, CancellationToken ct = default)
        => System.Text.Encoding.UTF8.GetString(await ReadAllBytesAsync(relativePath, ct));

    public void Delete(string relativePath)
    {
        _s3.DeleteObjectAsync(_bucketName, relativePath).GetAwaiter().GetResult();
    }
}
