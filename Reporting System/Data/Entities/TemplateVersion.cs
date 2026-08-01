namespace Reporting_System.Data.Entities;

public class TemplateVersion
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid TemplateId { get; set; }
    public int VersionNumber { get; set; }

    // Path relative to the storage root, e.g. templates/{templateId}/v{n}.repx
    public string FileRelativePath { get; set; } = "";
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public Template? Template { get; set; }
}
