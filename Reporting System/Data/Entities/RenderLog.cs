namespace Reporting_System.Data.Entities;

// One row per render attempt through the API — the audit trail for "who
// produced what document, when, and with which credential". Also the table a
// per-company usage quota would be counted against.
public class RenderLog
{
    public Guid Id { get; set; } = Guid.NewGuid();

    public Guid CompanyId { get; set; }
    public Company? Company { get; set; }

    // Nullable, and the name is duplicated below, so history survives the
    // template being deleted. An audit trail that disappears along with the
    // thing it recorded isn't an audit trail.
    public Guid? TemplateId { get; set; }
    public Template? Template { get; set; }
    public string TemplateName { get; set; } = "";

    // Null when a render is triggered from the signed-in web UI rather than by
    // an external caller holding a key.
    public Guid? ApiKeyId { get; set; }

    public string Format { get; set; } = "pdf";
    public bool Succeeded { get; set; }

    // Populated only on failure; the message shown to the caller, so the log
    // and the API response can be reconciled after the fact.
    public string? FailureReason { get; set; }

    public int OutputBytes { get; set; }
    public int DurationMs { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}
