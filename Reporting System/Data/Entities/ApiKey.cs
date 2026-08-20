namespace Reporting_System.Data.Entities;

// A machine-to-machine credential for the render API. The raw key is shown to
// the Master exactly once, at creation — only its SHA-256 hash and a short
// display prefix (e.g. "rk_live_a1b2c3d4") are ever persisted.
public class ApiKey
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid CompanyId { get; set; }
    public Company? Company { get; set; }

    public string Name { get; set; } = "";
    public string Prefix { get; set; } = "";
    public string KeyHash { get; set; } = "";

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime? LastUsedAt { get; set; }
    public DateTime? RevokedAt { get; set; }

    public bool IsActive => RevokedAt == null;
}
