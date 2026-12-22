using FlagForge.Domain.Entities;
using FlagForge.Domain.Enums;
using FlagForge.Domain.Exceptions;
using FlagForge.Domain.Validation;

namespace FlagForge.UnitTests;

public sealed class ValidationTests
{
    [Theory]
    [InlineData("new-checkout")]
    [InlineData("a1")]
    [InlineData("feature.flag_name")]
    public void ValidKeys_AreAccepted(string key) => FlagValidator.ValidateKey(key);

    [Theory]
    [InlineData("")]
    [InlineData("A")]
    [InlineData("1flag")]
    [InlineData("bad key")]
    public void InvalidKeys_AreRejected(string key) =>
        Assert.Throws<ValidationException>(() => FlagValidator.ValidateKey(key));

    [Fact]
    public void VariantWeights_MustSumToOneHundred()
    {
        var config = new FlagEnvironmentConfig
        {
            RolloutPercentage = 100,
            Variants =
            [
                new ExperimentVariant { Key = "a", Weight = 40 },
                new ExperimentVariant { Key = "b", Weight = 40 }
            ]
        };

        var ex = Assert.Throws<ValidationException>(() => FlagValidator.ValidateEnvironmentConfig(config));
        Assert.Contains(ex.Errors, e => e.Contains("sum to 100", StringComparison.Ordinal));
    }

    [Fact]
    public void VariantWeights_SummingToOneHundred_AreAccepted()
    {
        var config = new FlagEnvironmentConfig
        {
            RolloutPercentage = 25,
            DefaultVariant = "control",
            Variants =
            [
                new ExperimentVariant { Key = "control", Weight = 50 },
                new ExperimentVariant { Key = "treatment", Weight = 50 }
            ]
        };

        FlagValidator.ValidateEnvironmentConfig(config);
    }

    [Fact]
    public void Promotion_AllowsOnlyAdjacentForwardSteps()
    {
        FlagValidator.ValidatePromotion(FlagEnvironment.Dev, FlagEnvironment.Staging);
        FlagValidator.ValidatePromotion(FlagEnvironment.Staging, FlagEnvironment.Prod);
        Assert.Throws<ValidationException>(() => FlagValidator.ValidatePromotion(FlagEnvironment.Dev, FlagEnvironment.Prod));
        Assert.Throws<ValidationException>(() => FlagValidator.ValidatePromotion(FlagEnvironment.Prod, FlagEnvironment.Staging));
        Assert.Throws<ValidationException>(() => FlagValidator.ValidatePromotion(FlagEnvironment.Staging, FlagEnvironment.Dev));
    }

    [Fact]
    public void EnvironmentParser_AcceptsAliases()
    {
        Assert.True(FlagEnvironments.TryParse("development", out var dev));
        Assert.Equal(FlagEnvironment.Dev, dev);
        Assert.True(FlagEnvironments.TryParse("production", out var prod));
        Assert.Equal(FlagEnvironment.Prod, prod);
        Assert.False(FlagEnvironments.TryParse("qa", out _));
    }
}
