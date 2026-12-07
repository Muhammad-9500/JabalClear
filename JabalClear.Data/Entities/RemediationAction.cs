using JabalClear.Data.Enums;

namespace JabalClear.Data.Entities;

public class RemediationAction
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid ShipmentId { get; set; }
    public RemediationChannel Channel { get; set; }
    public string Recipient { get; set; } = string.Empty;
    public string DraftSubject { get; set; } = string.Empty;
    public string DraftBody { get; set; } = string.Empty;
    public ApprovalStatus ApprovalStatus { get; set; } = ApprovalStatus.Pending;
    public int? ApprovedBy { get; set; }
    public DateTime? SentAt { get; set; }

    public Shipment Shipment { get; set; } = null!;
}
