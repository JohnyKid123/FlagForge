using FlagForge.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace FlagForge.Infrastructure.Persistence.Configurations;

public sealed class FeatureFlagConfiguration : IEntityTypeConfiguration<FeatureFlag>
{
    public void Configure(EntityTypeBuilder<FeatureFlag> builder)
    {
        builder.ToTable("flags");
        builder.HasKey(x => x.Id);
        builder.HasIndex(x => x.Key).IsUnique();
        builder.Property(x => x.Key).HasMaxLength(64).IsRequired();
        builder.Property(x => x.Name).HasMaxLength(128).IsRequired();
        builder.Property(x => x.Description).HasMaxLength(1024);
        builder.Property(x => x.Version).IsRequired();
        builder.OwnsOne(x => x.KillSwitch, owned =>
        {
            owned.Property(x => x.Enabled).HasColumnName("kill_switch_enabled");
            owned.Property(x => x.Reason).HasColumnName("kill_switch_reason").HasMaxLength(512);
            owned.Property(x => x.ActivatedAt).HasColumnName("kill_switch_activated_at");
            owned.Property(x => x.ActivatedBy).HasColumnName("kill_switch_activated_by").HasMaxLength(128);
        });
        builder.Navigation(x => x.KillSwitch).IsRequired();
        builder.HasMany(x => x.Environments)
            .WithOne()
            .HasForeignKey(x => x.FeatureFlagId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
