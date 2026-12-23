using Microsoft.EntityFrameworkCore;

namespace FieldInspectionPlatform.Data;

public class InspectionDbContext(DbContextOptions<InspectionDbContext> options) : DbContext(options)
{
    public DbSet<StaffUser> Users => Set<StaffUser>();
    public DbSet<Site> Sites => Set<Site>();
    public DbSet<Inspection> Inspections => Set<Inspection>();
    public DbSet<Certificate> Certificates => Set<Certificate>();
    public DbSet<EnforcementReferral> EnforcementReferrals => Set<EnforcementReferral>();
    public DbSet<AuditEvent> AuditEvents => Set<AuditEvent>();
    public DbSet<Setting> Settings => Set<Setting>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<StaffUser>().HasIndex(u => u.Email).IsUnique();
        modelBuilder.Entity<Certificate>().HasIndex(c => c.Number).IsUnique();
    }
}
