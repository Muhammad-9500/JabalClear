using System.Text.Json;

namespace JabalClear.Data.Entities;

public class AgentExecutionLog
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid ShipmentId { get; set; }
    public string AgentName { get; set; } = string.Empty;
    public string StepAction { get; set; } = string.Empty;
    public JsonDocument? InputPayload { get; set; }
    public JsonDocument? OutputPayload { get; set; }
    public int? ExecutionMs { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public Shipment Shipment { get; set; } = null!;
}
