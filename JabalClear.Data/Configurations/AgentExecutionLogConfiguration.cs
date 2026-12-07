using JabalClear.Data.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace JabalClear.Data.Configurations;

public sealed class AgentExecutionLogConfiguration : IEntityTypeConfiguration<AgentExecutionLog>
{
    public void Configure(EntityTypeBuilder<AgentExecutionLog> builder)
    {
        builder.ToTable("agent_execution_logs");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.AgentName).HasMaxLength(150).IsRequired();
        builder.Property(x => x.StepAction).HasMaxLength(250).IsRequired();
        builder.Property(x => x.InputPayload).HasColumnType("jsonb");
        builder.Property(x => x.OutputPayload).HasColumnType("jsonb");
        builder.Property(x => x.CreatedAt).HasColumnType("timestamp with time zone");
        builder.HasIndex(x => new { x.ShipmentId, x.AgentName, x.CreatedAt });
        builder.HasOne(x => x.Shipment)
            .WithMany(x => x.AgentExecutionLogs)
            .HasForeignKey(x => x.ShipmentId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
