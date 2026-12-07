using JabalClear.Data.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace JabalClear.Data.Configurations;

public sealed class TariffClassificationConfiguration : IEntityTypeConfiguration<TariffClassification>
{
    public void Configure(EntityTypeBuilder<TariffClassification> builder)
    {
        builder.ToTable("tariff_classifications");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.GccHsCode).HasMaxLength(20).IsRequired();
        builder.Property(x => x.DestinationCetHsCode).HasMaxLength(20).IsRequired();
        builder.Property(x => x.ConfidenceScore).HasPrecision(5, 4);
        builder.Property(x => x.DutyRatePct).HasPrecision(5, 2);
        builder.Property(x => x.EstimatedDutyAed).HasPrecision(18, 2);
        builder.Property(x => x.EstimatedDutyLocal).HasPrecision(18, 2);
        builder.Property(x => x.RequiredPermits).HasColumnType("jsonb");
        builder.Property(x => x.LegalCitation).HasMaxLength(2000);
        builder.HasIndex(x => x.ReconciledItemId);
        builder.HasIndex(x => new { x.GccHsCode, x.DestinationCetHsCode });
        builder.HasOne(x => x.ReconciledItem)
            .WithMany(x => x.TariffClassifications)
            .HasForeignKey(x => x.ReconciledItemId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
