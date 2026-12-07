namespace JabalClear.Data.Entities;

public class ReconciledItem
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid ShipmentId { get; set; }
    public string RawDescription { get; set; } = string.Empty;
    public string NormalizedDescription { get; set; } = string.Empty;
    public decimal Quantity { get; set; }
    public decimal? UnitWeightKg { get; set; }
    public decimal? TotalWeightKg { get; set; }
    public decimal? FobValue { get; set; }
    public bool DiscrepancyFlag { get; set; }
    public string? DiscrepancyReason { get; set; }

    public Shipment Shipment { get; set; } = null!;
    public ICollection<TariffClassification> TariffClassifications { get; set; } = new List<TariffClassification>();
}
