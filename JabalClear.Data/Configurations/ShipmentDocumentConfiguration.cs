using JabalClear.Data.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace JabalClear.Data.Configurations;

public sealed class ShipmentDocumentConfiguration : IEntityTypeConfiguration<ShipmentDocument>
{
    public void Configure(EntityTypeBuilder<ShipmentDocument> builder)
    {
        builder.ToTable("shipment_documents");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.DocType).HasConversion<string>().HasMaxLength(32).IsRequired();
        builder.Property(x => x.FileUrl).HasMaxLength(2048).IsRequired();
        builder.Property(x => x.Metadata).HasColumnType("jsonb");
        builder.Property(x => x.RawOcrJson).HasColumnType("jsonb");
        builder.Property(x => x.UploadedAt).HasColumnType("timestamp with time zone");
        builder.HasIndex(x => new { x.ShipmentId, x.DocType });
        builder.HasOne(x => x.Shipment)
            .WithMany(x => x.Documents)
            .HasForeignKey(x => x.ShipmentId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
