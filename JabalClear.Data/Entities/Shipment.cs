using JabalClear.Data.Enums;

namespace JabalClear.Data.Entities;

public class Shipment
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public int? UserId { get; set; }
    public string OriginHub { get; set; } = string.Empty;
    public string DestinationCountry { get; set; } = string.Empty;
    public string DestinationPort { get; set; } = string.Empty;
    public string Incoterms { get; set; } = string.Empty;
    public decimal TotalInvoiceValue { get; set; }
    public string Currency { get; set; } = string.Empty;
    public ShipmentStatus Status { get; set; } = ShipmentStatus.Ingested;
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public ICollection<ShipmentDocument> Documents { get; set; } = new List<ShipmentDocument>();
    public ICollection<ReconciledItem> ReconciledItems { get; set; } = new List<ReconciledItem>();
    public ICollection<AgentExecutionLog> AgentExecutionLogs { get; set; } = new List<AgentExecutionLog>();
    public ICollection<RemediationAction> RemediationActions { get; set; } = new List<RemediationAction>();
}
