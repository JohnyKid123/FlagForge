using FlagForge.Application.Abstractions;
using FlagForge.Domain.Entities;
using FlagForge.Domain.Enums;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace FlagForge.Infrastructure.Persistence;

public sealed class SeedOptions
{
    public const string SectionName = "Seed";

    public bool Enabled { get; set; } = true;

    public string AdminApiKey { get; set; } = "ff_admin_local_dev_key_change_me";

    public string SdkApiKey { get; set; } = "ff_sdk_local_dev_key_change_me";
}

public sealed class DatabaseInitializer
{
    private readonly FlagForgeDbContext _db;
    private readonly IApiKeyHasher _hasher;
    private readonly IClock _clock;
    private readonly SeedOptions _seed;
    private readonly ILogger<DatabaseInitializer> _logger;

    public DatabaseInitializer(
        FlagForgeDbContext db,
        IApiKeyHasher hasher,
        IClock clock,
        IOptions<SeedOptions> seed,
        ILogger<DatabaseInitializer> logger)
    {
        _db = db;
        _hasher = hasher;
        _clock = clock;
        _seed = seed.Value;
        _logger = logger;
    }

    public async Task InitializeAsync(CancellationToken cancellationToken = default)
    {
        await _db.Database.EnsureCreatedAsync(cancellationToken).ConfigureAwait(false);

        if (!_seed.Enabled)
        {
            return;
        }

        await SeedKeyAsync("local-admin", ApiKeyKind.Admin, _seed.AdminApiKey, cancellationToken).ConfigureAwait(false);
        await SeedKeyAsync("local-sdk", ApiKeyKind.Sdk, _seed.SdkApiKey, cancellationToken).ConfigureAwait(false);
        await SeedDemoFlagsAsync(cancellationToken).ConfigureAwait(false);
        await _db.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
        _logger.LogInformation("FlagForge database initialized.");
    }

    private async Task SeedKeyAsync(string name, ApiKeyKind kind, string plaintext, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(plaintext))
        {
            return;
        }

        var hash = _hasher.Hash(plaintext);
        if (await _db.ApiKeys.AnyAsync(x => x.Hash == hash, cancellationToken).ConfigureAwait(false))
        {
            return;
        }

        _db.ApiKeys.Add(new ApiKeyCredential
        {
            Id = Guid.NewGuid(),
            Name = name,
            Kind = kind,
            Prefix = _hasher.PrefixOf(plaintext),
            Hash = hash,
            CreatedAt = _clock.UtcNow
        });
    }

    private async Task SeedDemoFlagsAsync(CancellationToken cancellationToken)
    {
        if (await _db.Flags.AnyAsync(cancellationToken).ConfigureAwait(false))
        {
            return;
        }

        var now = _clock.UtcNow;
        var checkout = FeatureFlag.Create("new-checkout", "New Checkout", "Progressive rollout of the redesigned checkout.", now);
        Configure(checkout, FlagEnvironment.Dev, enabled: true, rollout: 100);
        Configure(checkout, FlagEnvironment.Staging, enabled: true, rollout: 50);
        Configure(checkout, FlagEnvironment.Prod, enabled: true, rollout: 10);

        var hero = FeatureFlag.Create("homepage-hero", "Homepage Hero Experiment", "Weighted A/B split for the homepage hero.", now);
        foreach (var environment in FlagEnvironments.All)
        {
            var config = hero.RequireEnvironment(environment);
            config.Enabled = environment != FlagEnvironment.Prod;
            config.RolloutPercentage = 100;
            config.DefaultVariant = "control";
            config.Variants =
            [
                new ExperimentVariant { Key = "control", Weight = 50 },
                new ExperimentVariant { Key = "treatment", Weight = 50 }
            ];
        }

        _db.Flags.AddRange(checkout, hero);
        _db.AuditEntries.Add(ImmutableAuditEntry.Create(now, "system", AuditAction.FlagCreated, "Seeded demo flags.", "new-checkout"));
    }

    private static void Configure(FeatureFlag flag, FlagEnvironment environment, bool enabled, double rollout)
    {
        var config = flag.RequireEnvironment(environment);
        config.Enabled = enabled;
        config.RolloutPercentage = rollout;
    }
}

public static class DatabaseInitializerExtensions
{
    public static async Task InitializeFlagForgeDatabaseAsync(this IServiceProvider services, CancellationToken cancellationToken = default)
    {
        using var scope = services.CreateScope();
        var initializer = scope.ServiceProvider.GetRequiredService<DatabaseInitializer>();
        await initializer.InitializeAsync(cancellationToken).ConfigureAwait(false);
    }
}
