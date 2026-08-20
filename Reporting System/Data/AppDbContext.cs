using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using Reporting_System.Data.Entities;

namespace Reporting_System.Data;

public class AppDbContext : IdentityDbContext<ApplicationUser, IdentityRole<Guid>, Guid>
{
    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options) { }

    public DbSet<Company> Companies => Set<Company>();
    public DbSet<Template> Templates => Set<Template>();
    public DbSet<TemplateVersion> TemplateVersions => Set<TemplateVersion>();
    public DbSet<DataSource> DataSources => Set<DataSource>();
    public DbSet<StoredFile> StoredFiles => Set<StoredFile>();
    public DbSet<ApiKey> ApiKeys => Set<ApiKey>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.Entity<ApplicationUser>(e =>
        {
            e.HasOne(u => u.Company)
                .WithMany(c => c.Users)
                .HasForeignKey(u => u.CompanyId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<StoredFile>(e =>
        {
            e.HasIndex(f => f.RelativePath).IsUnique();
        });

        modelBuilder.Entity<Template>(e =>
        {
            e.HasIndex(t => t.CompanyId);
            e.HasOne(t => t.Company)
                .WithMany()
                .HasForeignKey(t => t.CompanyId)
                .OnDelete(DeleteBehavior.Restrict);
            e.HasMany(t => t.Versions)
                .WithOne(v => v.Template)
                .HasForeignKey(v => v.TemplateId)
                .OnDelete(DeleteBehavior.Cascade);
            e.HasOne(t => t.CurrentVersion)
                .WithMany()
                .HasForeignKey(t => t.CurrentVersionId)
                .OnDelete(DeleteBehavior.Restrict);
            e.HasOne(t => t.DefaultDataSource)
                .WithMany()
                .HasForeignKey(t => t.DefaultDataSourceId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<DataSource>(e =>
        {
            e.HasIndex(d => d.CompanyId);
            e.HasOne(d => d.Company)
                .WithMany()
                .HasForeignKey(d => d.CompanyId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<ApiKey>(e =>
        {
            e.HasIndex(k => k.CompanyId);
            e.HasIndex(k => k.KeyHash).IsUnique();
            e.HasOne(k => k.Company)
                .WithMany()
                .HasForeignKey(k => k.CompanyId)
                .OnDelete(DeleteBehavior.Restrict);
        });
    }
}
