using FlagForge.Domain.Entities;
using FlagForge.Domain.Enums;
using FlagForge.Infrastructure.Persistence;
using FlagForge.Infrastructure.Security;
using Microsoft.EntityFrameworkCore;

namespace FlagForge.UnitTests;

public sealed class InfrastructureTests
{
    [Fact]
    public void ApiKeyHasher_ProducesStableSha256AndSdkPrefix()
    {
        var hasher = new ApiKeyHasher();
        var key = hasher.CreateSdkKey();
        Assert.StartsWith("ff_sdk_", key, StringComparison.Ordinal);
        Assert.Equal(hasher.Hash(key), hasher.Hash(key));
        Assert.NotEqual(hasher.Hash(key), hasher.Hash(hasher.CreateSdkKey()));
        Assert.StartsWith("ff_admin_", hasher.CreateAdminKey(), StringComparison.Ordinal);
    }

    [Fact]
    public async Task AuditEntries_CannotBeModifiedOrDeleted()
    {
        var path = Path.Combine(Path.GetTempPath(), $"flagforge-audit-{Guid.NewGuid():N}.db");
        try
        {
            var options = new DbContextOptionsBuilder<FlagForgeDbContext>()
                .UseSqlite($"Data Source={path}")
                .Options;

            await using (var db = new FlagForgeDbContext(options))
            {
                await db.Database.EnsureCreatedAsync();
                db.AuditEntries.Add(ImmutableAuditEntry.Create(
                    DateTimeOffset.UtcNow,
                    "tester",
                    AuditAction.FlagCreated,
                    "created",
                    "audit-flag"));
                await db.SaveChangesAsync();
            }

            await using (var db = new FlagForgeDbContext(options))
            {
                var entry = await db.AuditEntries.SingleAsync();
                db.Entry(entry).Property(x => x.Summary).CurrentValue = "tampered";
                db.Entry(entry).State = EntityState.Modified;
                var ex = await Assert.ThrowsAsync<InvalidOperationException>(() => db.SaveChangesAsync());
                Assert.Contains("immutable", ex.Message, StringComparison.OrdinalIgnoreCase);
            }

            await using (var db = new FlagForgeDbContext(options))
            {
                var entry = await db.AuditEntries.SingleAsync();
                db.AuditEntries.Remove(entry);
                var ex = await Assert.ThrowsAsync<InvalidOperationException>(() => db.SaveChangesAsync());
                Assert.Contains("immutable", ex.Message, StringComparison.OrdinalIgnoreCase);
            }
        }
        finally
        {
            if (File.Exists(path))
            {
                File.Delete(path);
            }
        }
    }

    [Fact]
    public async Task SqliteStore_PersistsFlagGraph()
    {
        var path = Path.Combine(Path.GetTempPath(), $"flagforge-flag-{Guid.NewGuid():N}.db");
        try
        {
            var options = new DbContextOptionsBuilder<FlagForgeDbContext>()
                .UseSqlite($"Data Source={path}")
                .Options;

            var flag = FeatureFlag.Create("persist-flag", "Persist", "demo", DateTimeOffset.UtcNow);
            flag.RequireEnvironment(FlagEnvironment.Dev).Enabled = true;
            flag.RequireEnvironment(FlagEnvironment.Dev).Variants =
            [
                new ExperimentVariant { Key = "control", Weight = 100 }
            ];

            await using (var db = new FlagForgeDbContext(options))
            {
                await db.Database.EnsureCreatedAsync();
                db.Flags.Add(flag);
                await db.SaveChangesAsync();
            }

            await using (var db = new FlagForgeDbContext(options))
            {
                var loaded = await db.Flags.Include(f => f.Environments).SingleAsync(f => f.Key == "persist-flag");
                Assert.Equal("Persist", loaded.Name);
                Assert.True(loaded.RequireEnvironment(FlagEnvironment.Dev).Enabled);
                Assert.Single(loaded.RequireEnvironment(FlagEnvironment.Dev).Variants);
            }
        }
        finally
        {
            if (File.Exists(path))
            {
                File.Delete(path);
            }
        }
    }
}
