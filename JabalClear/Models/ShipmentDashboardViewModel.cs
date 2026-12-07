using JabalClear.Data.Enums;

namespace JabalClear.Models;

public sealed class ShipmentDashboardViewModel
{
    public Guid ShipmentId { get; init; }
    public string OriginHub { get; init; } = string.Empty;
    public string DestinationCountry { get; init; } = string.Empty;
    public string DestinationPort { get; init; } = string.Empty;
    public string Currency { get; init; } = string.Empty;
    public decimal TotalInvoiceValue { get; init; }
    public ShipmentStatus Status { get; init; }
    public DateTime CreatedAt { get; init; }
    public ComplianceDashboardViewModel Audit { get; init; } = new();
    public IReadOnlyList<ReconciledItemViewModel> Items { get; init; } = [];
    public IReadOnlyList<RemediationStatusViewModel> Remediations { get; init; } = [];
}

public sealed class ComplianceDashboardViewModel
{
    public SeverityRating OverallSeverity { get; init; }
    public bool RequiresHumanApproval { get; init; }
    public decimal FxRateAedToNgn { get; init; }
    public decimal TotalDutyAed { get; init; }
    public decimal TotalDutyNgn { get; init; }
    public decimal TotalVatAed { get; init; }
    public decimal TotalVatNgn { get; init; }
    public IReadOnlyList<ComplianceFindingViewModel> Findings { get; init; } = [];
    public IReadOnlyList<RegulatoryRuleViewModel> RegulatoryRules { get; init; } = [];
}

public sealed class RegulatoryRuleViewModel
{
    public string RuleName { get; init; } = string.Empty;
    public bool IsRequired { get; init; }
    public bool IsSatisfied { get; init; }
    public SeverityRating Severity { get; init; }
    public string Message { get; init; } = string.Empty;
    public string? LegalCitation { get; init; }
}

public sealed class ReconciledItemViewModel
{
    public Guid Id { get; init; }
    public string Description { get; init; } = string.Empty;
    public string NormalizedDescription { get; init; } = string.Empty;
    public decimal Quantity { get; init; }
    public decimal? TotalWeightKg { get; init; }
    public decimal? FobValue { get; init; }
    public bool HasDiscrepancy { get; init; }
    public string? DiscrepancyReason { get; init; }
    public IReadOnlyList<TariffClassificationViewModel> Classifications { get; init; } = [];
}

public sealed class TariffClassificationViewModel
{
    public string GccHsCode { get; init; } = string.Empty;
    public string NigeriaHsCode { get; init; } = string.Empty;
    public decimal ConfidenceScore { get; init; }
    public decimal GccDutyRatePct { get; init; }
    public decimal NigeriaDutyRatePct { get; init; }
    public decimal EstimatedDutyAed { get; init; }
    public decimal EstimatedDutyNgn { get; init; }
    public decimal EstimatedVatAed { get; init; }
    public decimal EstimatedVatNgn { get; init; }
    public string Permits { get; init; } = string.Empty;
    public string? LegalCitation { get; init; }
}

public sealed class ComplianceFindingViewModel
{
    public Guid? ItemId { get; init; }
    public SeverityRating Severity { get; init; }
    public string Rule { get; init; } = string.Empty;
    public string Message { get; init; } = string.Empty;
    public string? LegalCitation { get; init; }
}

public sealed class RemediationStatusViewModel
{
    public Guid Id { get; init; }
    public ApprovalStatus Status { get; init; }
    public string Recipient { get; init; } = string.Empty;
    public string Subject { get; init; } = string.Empty;
    public DateTime? SentAt { get; init; }
}
