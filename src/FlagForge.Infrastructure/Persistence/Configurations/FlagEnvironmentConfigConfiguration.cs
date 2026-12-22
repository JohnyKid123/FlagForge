using System.Text.Json;
using System.Text.Json.Serialization;
using FlagForge.Domain.Entities;
using FlagForge.Domain.Enums;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.ChangeTracking;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace FlagForge.Infrastructure.Persistence.Configurations;

public sealed class FlagEnvironmentConfigConfiguration : IEntityTypeConfiguration<FlagEnvironmentConfig>
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        Converters = { new JsonStringEnumConverter() }
    };

    public void Configure(EntityTypeBuilder<FlagEnvironmentConfig> builder)
    {
        builder.ToTable("flag_environments");
        builder.HasKey(x => x.Id);
        builder.HasIndex(x => new { x.FeatureFlagId, x.Environment }).IsUnique();
        builder.Property(x => x.Environment).HasConversion<string>().HasMaxLength(16);
        builder.Property(x => x.DefaultVariant).HasMaxLength(64);

        builder.Property(x => x.TargetingRules)
            .HasConversion(
                v => JsonSerializer.Serialize(v, JsonOptions),
                v => JsonSerializer.Deserialize<List<TargetingRule>>(v, JsonOptions) ?? new List<TargetingRule>())
            .Metadata.SetValueComparer(CreateListComparer<TargetingRule>());

        builder.Property(x => x.Variants)
            .HasConversion(
                v => JsonSerializer.Serialize(v, JsonOptions),
                v => JsonSerializer.Deserialize<List<ExperimentVariant>>(v, JsonOptions) ?? new List<ExperimentVariant>())
            .Metadata.SetValueComparer(CreateListComparer<ExperimentVariant>());
    }

    private static ValueComparer<List<T>> CreateListComparer<T>() =>
        new(
            (left, right) => JsonSerializer.Serialize(left, JsonOptions) == JsonSerializer.Serialize(right, JsonOptions),
            value => JsonSerializer.Serialize(value, JsonOptions).GetHashCode(StringComparison.Ordinal),
            value => JsonSerializer.Deserialize<List<T>>(JsonSerializer.Serialize(value, JsonOptions), JsonOptions) ?? new List<T>());
}
