using JabalClear.Shared.Dtos;

namespace JabalClear.Models;

public sealed class ShipmentDetailsViewModel
{
    public Guid ShipmentId { get; init; }
    public string OriginHub { get; init; } = string.Empty;
    public string DestinationCountry { get; init; } = string.Empty;
    public string DestinationPort { get; init; } = string.Empty;
    public string Incoterms { get; init; } = string.Empty;
    public string Currency { get; init; } = string.Empty;
    public decimal InvoiceValue { get; init; }
    public string DisplayStatus { get; init; } = string.Empty;
    public DateTime CreatedAt { get; init; }
    public string? SupplierName { get; init; }
    public string? SupplierEmail { get; init; }
    public ComplianceDashboardViewModel Audit { get; init; } = new();
    public DocumentHeaderMetadataDto? InvoiceHeader { get; init; }
    public DocumentHeaderMetadataDto? PackingListHeader { get; init; }
    public IReadOnlyList<ReconciledItemViewModel> Items { get; init; } = [];
    public IReadOnlyList<ExecutionLogEntryViewModel> Timeline { get; init; } = [];
    public RemediationPreviewViewModel? Remediation { get; init; }
}
