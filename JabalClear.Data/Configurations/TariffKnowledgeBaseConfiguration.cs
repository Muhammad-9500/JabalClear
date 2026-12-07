using JabalClear.Data.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace JabalClear.Data.Configurations;

public sealed class TariffKnowledgeBaseConfiguration : IEntityTypeConfiguration<TariffKnowledgeBase>
{
    public void Configure(EntityTypeBuilder<TariffKnowledgeBase> builder)
    {
        builder.ToTable("tariff_knowledge_base");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Jurisdiction).HasConversion<string>().HasMaxLength(32).IsRequired();
        builder.Property(x => x.HsCode).HasMaxLength(20).IsRequired();
        builder.Property(x => x.Description).HasMaxLength(1000).IsRequired();
        builder.Property(x => x.DutyRatePct).HasPrecision(5, 2);
        builder.Property(x => x.PermitRules).HasColumnType("jsonb");
        builder.Property(x => x.Embedding).HasColumnType("double precision[]");
        builder.HasIndex(x => new { x.Jurisdiction, x.HsCode });
        builder.HasIndex(x => x.Description);
    }
}
