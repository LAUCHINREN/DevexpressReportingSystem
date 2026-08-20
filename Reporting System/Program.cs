using Amazon.S3;
using DevExpress.AspNetCore;
using DevExpress.AspNetCore.Reporting;
using DevExpress.XtraReports.Expressions;
using DevExpress.XtraReports.Security;
using DevExpress.XtraReports.Services;
using DevExpress.XtraReports.Web.Extensions;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.OpenApi;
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
    })
    .AddEntityFrameworkStores<AppDbContext>()
    .AddDefaultTokenProviders();

builder.Services.ConfigureApplicationCookie(options =>
{
    options.LoginPath = "/Account/Login";
    options.AccessDeniedPath = "/Account/AccessDenied";
    options.LogoutPath = "/Account/Logout";
});

// Adds the API key scheme alongside Identity's cookie scheme — doesn't touch
// the default scheme, so the browser UI's login is unaffected. Endpoints opt
// into this one explicitly via [Authorize(AuthenticationSchemes = "ApiKey")].
builder.Services.AddAuthentication()
    .AddScheme<ApiKeyAuthenticationOptions, ApiKeyAuthenticationHandler>(
        ApiKeyAuthenticationOptions.SchemeName, options => { });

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

ScriptPermissionManager.GlobalInstance = new ScriptPermissionManager(ExecutionMode.Unrestricted);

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

app.UseAuthentication();
app.UseAuthorization();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Templates}/{action=Index}/{id?}");

app.Run();
