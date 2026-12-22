using FlagForge.Application.Caching;
using FlagForge.Application.Contracts;
using FlagForge.Application.Services;
using FlagForge.Domain.Enums;

namespace FlagForge.UnitTests;

public sealed class ApplicationServiceTests
{
    [Fact]
    public async Task CreateFlag_InitializesAllEnvironmentsAndAudit()
    {
        var harness = Harness.Create();
        var created = await harness.Management.CreateAsync(
            new CreateFlagRequest { Key = "payments-v2", Name = "Payments V2" },
            "tester");

        Assert.Equal("payments-v2", created.Key);
        Assert.Equal(3, created.Environments.Count);
        Assert.Contains(created.Environments, e => e.Environment == "dev");
        Assert.Contains(created.Environments, e => e.Environment == "staging");
        Assert.Contains(created.Environments, e => e.Environment == "prod");
        Assert.Contains(harness.Audit.Entries, e => e.Action == AuditAction.FlagCreated);
    }

    [Fact]
    public async Task CreateFlag_DuplicateKey_ThrowsConflict()
    {
        var harness = Harness.Create();
        await harness.Management.CreateAsync(new CreateFlagRequest { Key = "dup-flag", Name = "Dup" }, "tester");
        await Assert.ThrowsAsync<Domain.Exceptions.ConflictException>(() =>
            harness.Management.CreateAsync(new CreateFlagRequest { Key = "dup-flag", Name = "Dup" }, "tester"));
    }

    [Fact]
    public async Task UpdateEnvironment_IncrementsVersionAndInvalidatesCache()
    {
        var harness = Harness.Create();
        await harness.Management.CreateAsync(new CreateFlagRequest { Key = "search-ui", Name = "Search" }, "tester");
        var updated = await harness.Management.UpdateEnvironmentAsync(
            "search-ui",
            "dev",
            new UpdateEnvironmentRequest { Enabled = true, RolloutPercentage = 100 },
            "tester");

        Assert.Equal(2, updated.Version);
        Assert.True(updated.Environments.Single(e => e.Environment == "dev").Enabled);
        Assert.Contains(harness.Broadcaster.Events, e => e.Action == "environment_updated" && e.Environment == "dev");
    }

    [Fact]
    public async Task Promote_CopiesSnapshotAndReturnsDiff()
    {
        var harness = Harness.Create();
        await harness.Management.CreateAsync(new CreateFlagRequest { Key = "promo-flag", Name = "Promo" }, "tester");
        await harness.Management.UpdateEnvironmentAsync(
            "promo-flag",
            "dev",
            new UpdateEnvironmentRequest
            {
                Enabled = true,
                RolloutPercentage = 40,
                DefaultVariant = "control",
                Variants =
                [
                    new ExperimentVariantDto { Key = "control", Weight = 70 },
                    new ExperimentVariantDto { Key = "treatment", Weight = 30 }
                ]
            },
            "tester");

        var promotion = await harness.Management.PromoteAsync(
            "promo-flag",
            new PromoteRequest { From = "dev", To = "staging" },
            "tester");

        Assert.Equal("dev", promotion.From);
        Assert.Equal("staging", promotion.To);
        Assert.Contains(promotion.Diff, d => d.Contains("enabled", StringComparison.Ordinal));

        var flag = await harness.Management.GetAsync("promo-flag");
        var staging = flag.Environments.Single(e => e.Environment == "staging");
        Assert.True(staging.Enabled);
        Assert.Equal(40, staging.RolloutPercentage);
        Assert.Equal(2, staging.Variants.Count);
        Assert.Contains(harness.Audit.Entries, e => e.Action == AuditAction.EnvironmentPromoted);
    }

    [Fact]
    public async Task Promote_RejectsSkippingStaging()
    {
        var harness = Harness.Create();
        await harness.Management.CreateAsync(new CreateFlagRequest { Key = "skip-flag", Name = "Skip" }, "tester");
        await Assert.ThrowsAsync<Domain.Exceptions.ValidationException>(() =>
            harness.Management.PromoteAsync("skip-flag", new PromoteRequest { From = "dev", To = "prod" }, "tester"));
    }

    [Fact]
    public async Task KillSwitch_DisablesEvaluationAndWritesAudit()
    {
        var harness = Harness.Create();
        await harness.Management.CreateAsync(new CreateFlagRequest { Key = "kill-me", Name = "Kill" }, "tester");
        await harness.Management.UpdateEnvironmentAsync(
            "kill-me",
            "prod",
            new UpdateEnvironmentRequest { Enabled = true, RolloutPercentage = 100 },
            "tester");

        await harness.Management.SetKillSwitchAsync("kill-me", new KillSwitchRequest { Enabled = true, Reason = "incident" }, "tester");

        var (response, _, _) = await harness.Evaluation.EvaluateAsync(
            new EvaluateRequest
            {
                FlagKey = "kill-me",
                Environment = "prod",
                Context = new EvaluationContextDto { UserId = "user-1" }
            },
            null);

        Assert.False(response.Enabled);
        Assert.Equal("kill_switch", response.Reason);
        Assert.Contains(harness.Audit.Entries, e => e.Action == AuditAction.KillSwitchActivated);
    }

    [Fact]
    public async Task EvaluateBatch_ReturnsRequestedFlags()
    {
        var harness = Harness.Create();
        await harness.Management.CreateAsync(new CreateFlagRequest { Key = "batch-a", Name = "A" }, "tester");
        await harness.Management.CreateAsync(new CreateFlagRequest { Key = "batch-b", Name = "B" }, "tester");
        await harness.Management.UpdateEnvironmentAsync(
            "batch-a",
            "dev",
            new UpdateEnvironmentRequest { Enabled = true, RolloutPercentage = 100 },
            "tester");

        var (batch, etag, notModified) = await harness.Evaluation.EvaluateBatchAsync(
            new EvaluateBatchRequest
            {
                Environment = "dev",
                FlagKeys = ["batch-a", "batch-b"],
                Context = new EvaluationContextDto { UserId = "user-9" }
            },
            null);

        Assert.False(notModified);
        Assert.False(string.IsNullOrWhiteSpace(etag));
        Assert.Equal(2, batch.Results.Count);
        Assert.True(batch.Results.Single(r => r.FlagKey == "batch-a").Enabled);
        Assert.False(batch.Results.Single(r => r.FlagKey == "batch-b").Enabled);
    }

    [Fact]
    public async Task Evaluate_HonorsIfNoneMatch()
    {
        var harness = Harness.Create();
        await harness.Management.CreateAsync(new CreateFlagRequest { Key = "etag-flag", Name = "ETag" }, "tester");
        var first = await harness.Evaluation.EvaluateAsync(
            new EvaluateRequest { FlagKey = "etag-flag", Environment = "dev", Context = new EvaluationContextDto { UserId = "u" } },
            null);

        var second = await harness.Evaluation.EvaluateAsync(
            new EvaluateRequest { FlagKey = "etag-flag", Environment = "dev", Context = new EvaluationContextDto { UserId = "u" } },
            first.ETag);

        Assert.True(second.NotModified);
        Assert.Equal(first.ETag, second.ETag);
    }

    [Fact]
    public async Task Cache_ETagChangesAfterMutation()
    {
        var harness = Harness.Create();
        await harness.Management.CreateAsync(new CreateFlagRequest { Key = "cache-flag", Name = "Cache" }, "tester");
        var before = await harness.Evaluation.EvaluateAsync(
            new EvaluateRequest { FlagKey = "cache-flag", Environment = "dev" },
            null);

        await harness.Management.UpdateEnvironmentAsync(
            "cache-flag",
            "dev",
            new UpdateEnvironmentRequest { Enabled = true, RolloutPercentage = 100 },
            "tester");

        var after = await harness.Evaluation.EvaluateAsync(
            new EvaluateRequest { FlagKey = "cache-flag", Environment = "dev" },
            before.ETag);

        Assert.False(after.NotModified);
        Assert.NotEqual(before.ETag, after.ETag);
        Assert.True(after.Response.Enabled);
    }

    [Fact]
    public void ETagMatcher_AcceptsQuotedAndWeakValidators()
    {
        Assert.True(EvaluationService.ETagMatches("\"abc\"", "\"abc\""));
        Assert.True(EvaluationService.ETagMatches("W/\"abc\"", "\"abc\""));
        Assert.False(EvaluationService.ETagMatches("\"zzz\"", "\"abc\""));
        Assert.False(EvaluationService.ETagMatches(null, "\"abc\""));
    }

    private sealed class Harness
    {
        public required FlagManagementService Management { get; init; }

        public required EvaluationService Evaluation { get; init; }

        public required InMemoryAuditRepository Audit { get; init; }

        public required RecordingBroadcaster Broadcaster { get; init; }

        public static Harness Create()
        {
            var flags = new InMemoryFlagRepository();
            var audit = new InMemoryAuditRepository();
            var cache = new FlagSnapshotCache();
            var broadcaster = new RecordingBroadcaster();
            var metrics = new NullMetrics();
            var clock = new FixedClock();
            var management = new FlagManagementService(flags, audit, new NoopUnitOfWork(), cache, broadcaster, clock, metrics);
            var evaluation = new EvaluationService(flags, cache, metrics);
            return new Harness
            {
                Management = management,
                Evaluation = evaluation,
                Audit = audit,
                Broadcaster = broadcaster
            };
        }
    }
}
