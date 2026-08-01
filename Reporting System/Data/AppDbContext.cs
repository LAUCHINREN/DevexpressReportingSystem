using Microsoft.EntityFrameworkCore;
using Reporting_System.Data.Entities;

namespace Reporting_System.Data;

public class AppDbContext : DbContext
{
    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options) { }

    public DbSet<Template> Templates => Set<Template>();
    public DbSet<TemplateVersion> TemplateVersions => Set<TemplateVersion>();
    public DbSet<DataSource> DataSources => Set<DataSource>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Template>(e =>
        {
            e.HasIndex(t => t.TenantId);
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
            e.HasIndex(d => d.TenantId);
        });
    }
}
