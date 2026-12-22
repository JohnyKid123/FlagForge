using FlagForge.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace FlagForge.Infrastructure.Persistence.Configurations;

public sealed class ImmutableAuditEntryConfiguration : IEntityTypeConfiguration<ImmutableAuditEntry>
{
    public void Configure(EntityTypeBuilder<ImmutableAuditEntry> builder)
    {
        builder.ToTable("audit_entries");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Actor).HasMaxLength(128).IsRequired();
        builder.Property(x => x.Action).HasConversion<string>().HasMaxLength(64);
        builder.Property(x => x.FlagKey).HasMaxLength(64);
        builder.Property(x => x.Environment).HasMaxLength(16);
        builder.Property(x => x.Summary).HasMaxLength(512).IsRequired();
        builder.HasIndex(x => x.OccurredAt);
        builder.HasIndex(x => x.FlagKey);
    }
}
