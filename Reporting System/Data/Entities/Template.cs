namespace Reporting_System.Data.Entities;

public class Template
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid CompanyId { get; set; }
    public Company? Company { get; set; }
    public string Name { get; set; } = "";
    public TemplateType Type { get; set; }
    public TemplateOrigin Origin { get; set; }
    public Guid? CurrentVersionId { get; set; }

    // The JSON data source uploaded alongside this template, used to give the
    // Report Designer a live field schema to bind against while designing.
    public Guid? DefaultDataSourceId { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;

    public TemplateVersion? CurrentVersion { get; set; }
    public DataSource? DefaultDataSource { get; set; }
    public List<TemplateVersion> Versions { get; set; } = new();
}
