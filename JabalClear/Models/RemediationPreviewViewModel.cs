using JabalClear.Data.Enums;

namespace JabalClear.Models;

public sealed class RemediationPreviewViewModel
{
    public Guid RemediationId { get; init; }
    public Guid ShipmentId { get; init; }
    public ApprovalStatus Status { get; init; }
    public string Recipient { get; init; } = string.Empty;
    public string Subject { get; init; } = string.Empty;
    public string EnglishBody { get; init; } = string.Empty;
    public string ArabicBody { get; init; } = string.Empty;
}
