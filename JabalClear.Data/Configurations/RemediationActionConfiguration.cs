using JabalClear.Data.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace JabalClear.Data.Configurations;

public sealed class RemediationActionConfiguration : IEntityTypeConfiguration<RemediationAction>
{
    public void Configure(EntityTypeBuilder<RemediationAction> builder)
    {
        builder.ToTable("remediation_actions");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Channel).HasConversion<string>().HasMaxLength(32).IsRequired();
        builder.Property(x => x.Recipient).HasMaxLength(320).IsRequired();
        builder.Property(x => x.DraftSubject).HasMaxLength(500).IsRequired();
        builder.Property(x => x.DraftBody).HasMaxLength(10000).IsRequired();
        builder.Property(x => x.ApprovalStatus).HasConversion<string>().HasMaxLength(32).IsRequired();
        builder.Property(x => x.SentAt).HasColumnType("timestamp with time zone");
        builder.HasIndex(x => new { x.ShipmentId, x.ApprovalStatus });
        builder.HasOne(x => x.Shipment)
            .WithMany(x => x.RemediationActions)
            .HasForeignKey(x => x.ShipmentId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
