namespace Reporting_System.Data.Entities;

// Single-tenant for now: every row carries this TenantId so real multi-tenancy
// (per-company auth, API keys) can be added later without a schema change.
public static class Tenancy
{
    public static readonly Guid DefaultTenantId = Guid.Parse("00000000-0000-0000-0000-000000000001");
}
