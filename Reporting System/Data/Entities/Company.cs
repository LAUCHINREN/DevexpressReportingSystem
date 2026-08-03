namespace Reporting_System.Data.Entities;

public class Company
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string Name { get; set; } = "";

    // Set/edited by the Admin; caps how many subaccounts the company's master can create.
    public int MaxSubaccounts { get; set; } = 3;

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public List<ApplicationUser> Users { get; set; } = new();
}
