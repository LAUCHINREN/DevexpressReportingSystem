namespace Reporting_System.Data.Entities;

public class DataSource
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid TenantId { get; set; } = Tenancy.DefaultTenantId;
    public string Name { get; set; } = "";

    // Path relative to the storage root, e.g. datasources/{id}.json
    public string FileRelativePath { get; set; } = "";
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;
}
