namespace Reporting_System.Data.Entities;

public static class Roles
{
    // Full control of the whole system; not tied to any company.
    public const string Admin = "Admin";

    // Owns a Company; always has full access within it; creates/manages subaccounts.
    public const string CompanyMaster = "CompanyMaster";

    // Belongs to a Company; access to each feature is individually granted by the master.
    public const string CompanySubaccount = "CompanySubaccount";
}
