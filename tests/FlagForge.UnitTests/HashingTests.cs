using FlagForge.Domain.Hashing;

namespace FlagForge.UnitTests;

public sealed class HashingTests
{
    [Fact]
    public void MurmurHash3_EmptyString_MatchesKnownVector()
    {
        Assert.Equal(0u, MurmurHash3.Hash32(string.Empty, 0));
    }

    [Fact]
    public void MurmurHash3_IsDeterministic()
    {
        var first = MurmurHash3.Hash32("new-checkout:user-42");
        var second = MurmurHash3.Hash32("new-checkout:user-42");
        Assert.Equal(first, second);
    }

    [Fact]
    public void RolloutBucket_SameUserAlwaysGetsSameSlot()
    {
        var a = RolloutBucket.Slot("homepage-hero", "user-7");
        var b = RolloutBucket.Slot("homepage-hero", "user-7");
        Assert.Equal(a, b);
        Assert.InRange(a, 0, RolloutBucket.SlotCount - 1);
    }

    [Fact]
    public void RolloutBucket_PercentageIsWithinRange()
    {
        var percentage = RolloutBucket.Percentage("new-checkout", "user-99");
        Assert.InRange(percentage, 0.0, 99.99);
    }

    [Fact]
    public void RolloutBucket_ZeroPercentNeverIncludes()
    {
        Assert.False(RolloutBucket.IsIncluded("flag", "user-1", 0));
    }

    [Fact]
    public void RolloutBucket_HundredPercentAlwaysIncludes()
    {
        Assert.True(RolloutBucket.IsIncluded("flag", "user-1", 100));
    }

    [Fact]
    public void RolloutBucket_DistributionIsApproximatelyUniform()
    {
        const int users = 10_000;
        var included = 0;
        for (var i = 0; i < users; i++)
        {
            if (RolloutBucket.IsIncluded("distribution-flag", $"user-{i}", 50))
            {
                included++;
            }
        }

        var ratio = included / (double)users;
        Assert.InRange(ratio, 0.45, 0.55);
    }

    [Fact]
    public void Sha256Bucketer_IsDeterministicAndDistinctFromEmpty()
    {
        var a = Sha256Bucketer.Hash32("flag:user");
        var b = Sha256Bucketer.Hash32("flag:user");
        Assert.Equal(a, b);
        Assert.NotEqual(a, Sha256Bucketer.Hash32("flag:other"));
    }

    [Fact]
    public void VariantAssigner_IsStickyForSameUser()
    {
        var variants = new List<Domain.Entities.ExperimentVariant>
        {
            new() { Key = "control", Weight = 50 },
            new() { Key = "treatment", Weight = 50 }
        };

        var first = VariantAssigner.Assign("homepage-hero", "user-11", variants, "control");
        var second = VariantAssigner.Assign("homepage-hero", "user-11", variants, "control");
        Assert.Equal(first, second);
        Assert.Contains(first, new[] { "control", "treatment" });
    }

    [Fact]
    public void VariantAssigner_RespectsWeightsApproximately()
    {
        var variants = new List<Domain.Entities.ExperimentVariant>
        {
            new() { Key = "control", Weight = 80 },
            new() { Key = "treatment", Weight = 20 }
        };

        var treatment = 0;
        const int users = 5000;
        for (var i = 0; i < users; i++)
        {
            if (VariantAssigner.Assign("weighted-flag", $"user-{i}", variants, null) == "treatment")
            {
                treatment++;
            }
        }

        var ratio = treatment / (double)users;
        Assert.InRange(ratio, 0.15, 0.25);
    }

    [Fact]
    public void VariantAssigner_FallsBackWhenNoVariants()
    {
        var assigned = VariantAssigner.Assign("flag", "user", [], "control");
        Assert.Equal("control", assigned);
    }
}
