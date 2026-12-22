using FlagForge.Application.Abstractions;
using FlagForge.Domain.Entities;
using FlagForge.Infrastructure.Persistence.Configurations;
using Microsoft.EntityFrameworkCore;

namespace FlagForge.Infrastructure.Persistence;

public sealed class FlagForgeDbContext : DbContext, IUnitOfWork
{
    public FlagForgeDbContext(DbContextOptions<FlagForgeDbContext> options)
        : base(options)
    {
    }

    public DbSet<FeatureFlag> Flags => Set<FeatureFlag>();

    public DbSet<FlagEnvironmentConfig> EnvironmentConfigs => Set<FlagEnvironmentConfig>();

    public DbSet<ImmutableAuditEntry> AuditEntries => Set<ImmutableAuditEntry>();

    public DbSet<ApiKeyCredential> ApiKeys => Set<ApiKeyCredential>();

    public override int SaveChanges(bool acceptAllChangesOnSuccess)
    {
        EnforceAuditImmutability();
        return base.SaveChanges(acceptAllChangesOnSuccess);
    }

    public override Task<int> SaveChangesAsync(bool acceptAllChangesOnSuccess, CancellationToken cancellationToken = default)
    {
        EnforceAuditImmutability();
        return base.SaveChangesAsync(acceptAllChangesOnSuccess, cancellationToken);
    }

    Task IUnitOfWork.SaveChangesAsync(CancellationToken cancellationToken) =>
        SaveChangesAsync(cancellationToken);

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.ApplyConfiguration(new FeatureFlagConfiguration());
        modelBuilder.ApplyConfiguration(new FlagEnvironmentConfigConfiguration());
        modelBuilder.ApplyConfiguration(new ImmutableAuditEntryConfiguration());
        modelBuilder.ApplyConfiguration(new ApiKeyCredentialConfiguration());
    }

    private void EnforceAuditImmutability()
    {
        foreach (var entry in ChangeTracker.Entries<ImmutableAuditEntry>())
        {
            if (entry.State is EntityState.Modified or EntityState.Deleted)
            {
                throw new InvalidOperationException("Audit entries are immutable and cannot be modified or deleted.");
            }
        }
    }
}
