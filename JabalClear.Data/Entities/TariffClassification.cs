using System.Text.Json;

namespace JabalClear.Data.Entities;

public class TariffClassification
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid ReconciledItemId { get; set; }
    public string GccHsCode { get; set; } = string.Empty;
    public string DestinationCetHsCode { get; set; } = string.Empty;
    public decimal ConfidenceScore { get; set; }
    public decimal DutyRatePct { get; set; }
    public decimal EstimatedDutyAed { get; set; }
    public decimal EstimatedDutyLocal { get; set; }
    public JsonDocument? RequiredPermits { get; set; }
    public string? LegalCitation { get; set; }

    public ReconciledItem ReconciledItem { get; set; } = null!;
}
