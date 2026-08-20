using Amazon.S3;
using DevExpress.AspNetCore;
using DevExpress.AspNetCore.Reporting;
using DevExpress.XtraReports.Expressions;
using DevExpress.XtraReports.Security;
using DevExpress.XtraReports.Services;
using DevExpress.XtraReports.Web.Extensions;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Reporting_System.Data;
using Reporting_System.Data.Entities;
using Reporting_System.Reporting;
using Reporting_System.Security;
using Reporting_System.Storage;
using ReportLib.Lib.CustomFunctions;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllersWithViews();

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

builder.Services.Configure<S3StorageOptions>(builder.Configuration.GetSection("S3"));
builder.Services.AddDefaultAWSOptions(builder.Configuration.GetAWSOptions());
builder.Services.AddAWSService<IAmazonS3>();

builder.Services.AddScoped<IReportFileStore, S3ReportFileStore>();
builder.Services.AddScoped<CurrentUserContext>();
builder.Services.AddScoped<ReportGenerationService>();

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
