namespace JabalClear.Models;

public sealed class ShipmentListViewModel
{
    public IReadOnlyList<ShipmentListItemViewModel> Shipments { get; init; } = [];
    public decimal TotalDutyAed { get; init; }
    public decimal TotalDutyNgn { get; init; }
    public int AwaitingApprovalCount { get; init; }
    public int CriticalCount { get; init; }
}

public sealed class ShipmentListItemViewModel
{
    public Guid Id { get; init; }
    public string Route { get; init; } = string.Empty;
    public string SupplierName { get; init; } = string.Empty;
    public string Currency { get; init; } = string.Empty;
    public decimal InvoiceValue { get; init; }
    public string DisplayStatus { get; init; } = string.Empty;
    public decimal EstimatedDutyAed { get; init; }
    public decimal EstimatedDutyNgn { get; init; }
    public DateTime CreatedAt { get; init; }
}
