namespace Reporting_System.Data.Entities;

// Backs IReportFileStore: REPX/JSON file bytes live in the database (RDS once
// deployed) instead of on local/instance disk, so nothing depends on a
// persistent local filesystem — important once this runs on Elastic Beanstalk,
// where instances are ephemeral and disk isn't shared across them.
public class StoredFile
{
    public Guid Id { get; set; } = Guid.NewGuid();

    // The same "templates/{id}/v1.repx" / "datasources/{id}.json" style key
    // every caller already used with the old local file store.
    public string RelativePath { get; set; } = "";

    public byte[] Content { get; set; } = [];
    public long SizeBytes { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;
}
