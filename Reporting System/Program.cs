using Amazon.S3;
using DevExpress.AspNetCore;
using DevExpress.AspNetCore.Reporting;
using DevExpress.XtraReports.Expressions;
using DevExpress.XtraReports.Security;
using DevExpress.XtraReports.Services;
using DevExpress.XtraReports.Web.Extensions;
using Microsoft.AspNetCore.HttpOverrides;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.OpenApi;
using System.Net;
using System.Threading.RateLimiting;
using Reporting_System.Data;
using Reporting_System.Data.Entities;
using Reporting_System.Reporting;
using Reporting_System.Security;
using Reporting_System.Storage;
using ReportLib.Lib.CustomFunctions;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllersWithViews()
    .AddJsonOptions(options =>
        options.JsonSerializerOptions.Converters.Add(new System.Text.Json.Serialization.JsonStringEnumConverter()));

builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(options =>
{
    options.SwaggerDoc("v1", new OpenApiInfo { Title = "Reporting System API", Version = "v1" });
    // Only the /api/v1 endpoints belong here — the MVC pages aren't a JSON API.
    options.DocInclusionPredicate((_, apiDesc) => apiDesc.RelativePath?.StartsWith("api/") == true);

    options.AddSecurityDefinition("ApiKey", new OpenApiSecurityScheme
    {
        Type = SecuritySchemeType.Http,
        Scheme = "bearer",
        Description = "An API key created from the ApiKeys page, e.g. \"rk_live_...\""
    });
    options.AddSecurityRequirement(document => new OpenApiSecurityRequirement
    {
        { new OpenApiSecuritySchemeReference("ApiKey", document), new List<string>() }
    });
});

builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseNpgsql(builder.Configuration.GetConnectionString("AppDb")));

builder.Services.AddIdentity<ApplicationUser, IdentityRole<Guid>>(options =>
    {
        options.Password.RequiredLength = 8;
        options.Password.RequireNonAlphanumeric = false;
        options.Password.RequireUppercase = false;
        options.SignIn.RequireConfirmedAccount = false;

        // Brute-force protection. AllowedForNewUsers matters: without it, every
        // account created from now on would be exempt from lockout entirely.
        options.Lockout.MaxFailedAccessAttempts = 5;
        options.Lockout.DefaultLockoutTimeSpan = TimeSpan.FromMinutes(15);
        options.Lockout.AllowedForNewUsers = true;
    })
    .AddEntityFrameworkStores<AppDbContext>()
    .AddDefaultTokenProviders();

builder.Services.ConfigureApplicationCookie(options =>
{
    options.LoginPath = "/Account/Login";
    options.AccessDeniedPath = "/Account/AccessDenied";
    options.LogoutPath = "/Account/Logout";

    // CloudFront answers on port 80 and redirects to HTTPS — but the browser
    // has already sent the request, and the cookie with it, before that
    // redirect arrives. Secure makes the browser withhold the cookie from any
    // plaintext request, so there is nothing on the wire to intercept.
    // Browsers exempt localhost, so development over http still works.
    options.Cookie.SecurePolicy = CookieSecurePolicy.Always;

    // Both are already the framework defaults; stated explicitly so the
    // protections are visible in one place and survive a future default change.
    options.Cookie.HttpOnly = true;
    options.Cookie.SameSite = SameSiteMode.Lax;
});

// The antiforgery cookie is deliberately NOT set to SecurePolicy.Always. Unlike
// the Identity cookie, which only stamps a flag, the antiforgery system checks
// HttpContext.Request.IsHttps and throws outright when it is false. That would
// break local development over http, and behind CloudFront the app only sees
// https if X-Forwarded-Proto survives the platform's nginx — a dependency not
// worth taking for a token that is not itself a credential.

// Adds the API key scheme alongside Identity's cookie scheme — doesn't touch
// the default scheme, so the browser UI's login is unaffected. Endpoints opt
// into this one explicitly via [Authorize(AuthenticationSchemes = "ApiKey")].
builder.Services.AddAuthentication()
    .AddScheme<ApiKeyAuthenticationOptions, ApiKeyAuthenticationHandler>(
        ApiKeyAuthenticationOptions.SchemeName, options => { });

// Behind Elastic Beanstalk's nginx, every request reaches Kestrel from
// localhost. Without this the rate limiter would drop every user into a single
// partition keyed on the proxy's own address — one attacker could then exhaust
// the limit for everybody — and the app would never see the original scheme.
builder.Services.Configure<ForwardedHeadersOptions>(options =>
{
    options.ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto;
    // Trust only the local reverse proxy, not arbitrary senders of the header.
    options.KnownNetworks.Clear();
    options.KnownProxies.Clear();
    options.KnownProxies.Add(IPAddress.Loopback);
    options.KnownProxies.Add(IPAddress.IPv6Loopback);
});

// Account lockout stops password guessing against a single account; this caps
// how fast an attacker can work across many accounts, and stops one API key
// from monopolising a shared single-instance deployment.
builder.Services.AddRateLimiter(options =>
{
    options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;

    options.AddPolicy(RateLimitPolicies.Credentials, context =>
        RateLimitPartition.GetFixedWindowLimiter(
            partitionKey: context.Connection.RemoteIpAddress?.ToString() ?? "unknown",
            factory: _ => new FixedWindowRateLimiterOptions
            {
                PermitLimit = 10,
                Window = TimeSpan.FromMinutes(1)
            }));

    options.AddPolicy(RateLimitPolicies.Api, context =>
        RateLimitPartition.GetFixedWindowLimiter(
            // Partitioned per API key rather than per IP: a company's integration
            // server has one address but legitimately high volume, and an IP
            // partition would let an attacker reset their budget by rotating
            // addresses. Falls back to IP when no key was supplied at all.
            partitionKey: context.Request.Headers.Authorization.ToString() is { Length: > 0 } auth
                ? auth
                : context.Connection.RemoteIpAddress?.ToString() ?? "unknown",
            factory: _ => new FixedWindowRateLimiterOptions
            {
                PermitLimit = 60,
                Window = TimeSpan.FromMinutes(1)
            }));
});

builder.Services.Configure<S3StorageOptions>(builder.Configuration.GetSection("S3"));
builder.Services.AddDefaultAWSOptions(builder.Configuration.GetAWSOptions());
builder.Services.AddAWSService<IAmazonS3>();

builder.Services.AddScoped<IReportFileStore, S3ReportFileStore>();
builder.Services.AddScoped<CurrentUserContext>();
builder.Services.AddScoped<ReportGenerationService>();
builder.Services.AddScoped<ReportRenderService>();

builder.Services.AddHttpContextAccessor();
builder.Services.AddDevExpressControls();

builder.Services.AddScoped<IReportProvider, CustomReportProvider>();
builder.Services.AddScoped<ReportStorageWebExtension, CustomReportStorageWebExtension>();

builder.Services.ConfigureReportingServices(cfg =>
{
    if (builder.Environment.IsDevelopment())
        cfg.UseDevelopmentMode();

    cfg.ConfigureWebDocumentViewer(viewer =>
    {
        viewer.UseCachedReportSourceBuilder();
    });

    cfg.ConfigureReportDesigner(designer => { });
});

// Templates are uploaded by any self-registered company, so embedded report
// scripts are untrusted code. Denying them outright removes a remote code
// execution path that would otherwise bypass every CompanyId check in the app.
// The custom functions registered below are a separate mechanism and are
// unaffected — expressions in templates keep working.
ScriptPermissionManager.GlobalInstance = new ScriptPermissionManager(ExecutionMode.Deny);

// Custom report expression functions (used by REPX templates, e.g. TZ() for timezone conversion)
CustomFunctions.Register(new SetDateTimezone());
CustomFunctions.Register(new FormatCurrency());
CustomFunctions.Register(new FormatNumber());
CustomFunctions.Register(new FilterArray());
CustomFunctions.Register(new JoinArrayOfString());
CustomFunctions.Register(new JoinArrayOfStringEx());
CustomFunctions.Register(new GetCurrencySymbol());
CustomFunctions.Register(new Tpl());

var app = builder.Build();

using (var scope = app.Services.CreateScope())
{
    await DataSeeder.SeedAsync(scope.ServiceProvider, app.Configuration);
}

// Must run before anything that reads the client's address or the request
// scheme — that includes HTTPS redirection and the rate limiter below.
app.UseForwardedHeaders();

app.UseDevExpressControls();

app.UseSwagger();
app.UseSwaggerUI(options =>
{
    options.SwaggerEndpoint("/swagger/v1/swagger.json", "Reporting System API v1");
});

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
}
else
{
    app.UseDeveloperExceptionPage();
}

app.UseHttpsRedirection();
app.UseStaticFiles();
app.UseRouting();

app.UseRateLimiter();

app.UseAuthentication();
app.UseAuthorization();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Templates}/{action=Index}/{id?}");

app.Run();
