namespace Reporting_System.Security;

// Named rate limit policies, configured in Program.cs and applied to actions
// with [EnableRateLimiting].
public static class RateLimitPolicies
{
    // Credential endpoints — login and registration. Partitioned by client IP.
    public const string Credentials = "credentials";

    // The render API. Partitioned by API key rather than IP.
    public const string Api = "api";
}
