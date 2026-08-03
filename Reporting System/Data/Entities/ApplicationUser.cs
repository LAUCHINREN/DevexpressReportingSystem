using Microsoft.AspNetCore.Identity;

namespace Reporting_System.Data.Entities;

public class ApplicationUser : IdentityUser<Guid>
{
    public string DisplayName { get; set; } = "";

    // Null only for Admin accounts, which aren't tied to a company.
    public Guid? CompanyId { get; set; }
    public Company? Company { get; set; }

    // Meaningful only for CompanySubaccount users; Admin and CompanyMaster always
    // have full access regardless of these flags, so they're ignored for those roles.
    // Design covers creating/uploading templates and data sources as well as using
    // the Report Designer itself — there's no separate "upload" permission. Export
    // isn't a separate flag either — anyone with Design or Preview can export.
    public bool CanDesign { get; set; }
    public bool CanPreview { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}
