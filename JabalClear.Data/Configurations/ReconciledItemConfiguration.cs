using JabalClear.Data.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace JabalClear.Data.Configurations;

public sealed class ReconciledItemConfiguration : IEntityTypeConfiguration<ReconciledItem>
{
    public void Configure(EntityTypeBuilder<ReconciledItem> builder)
    {
        builder.ToTable("reconciled_items");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.RawDescription).HasMaxLength(1000).IsRequired();
        builder.Property(x => x.NormalizedDescription).HasMaxLength(1000).IsRequired();
        builder.Property(x => x.Quantity).HasPrecision(18, 3);
        builder.Property(x => x.UnitWeightKg).HasPrecision(18, 3);
        builder.Property(x => x.TotalWeightKg).HasPrecision(18, 3);
        builder.Property(x => x.FobValue).HasPrecision(18, 2);
        builder.Property(x => x.DiscrepancyReason).HasMaxLength(2000);
        builder.HasIndex(x => new { x.ShipmentId, x.DiscrepancyFlag });
        builder.HasOne(x => x.Shipment)
            .WithMany(x => x.ReconciledItems)
            .HasForeignKey(x => x.ShipmentId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
