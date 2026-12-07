using System.Text.Json.Serialization;
using JabalClear.Data.Enums;

namespace JabalClear.Shared.Dtos;

public sealed record ComplianceAuditReportDto(
    [property: JsonPropertyName("shipment_id")] Guid ShipmentId,
    [property: JsonPropertyName("overall_severity")] SeverityRating OverallSeverity,
    [property: JsonPropertyName("requires_human_approval")] bool RequiresHumanApproval,
    [property: JsonPropertyName("classifications")] IReadOnlyList<ComplianceClassificationDto> Classifications,
    [property: JsonPropertyName("findings")] IReadOnlyList<ComplianceFindingDto> Findings,
    [property: JsonPropertyName("fx_rate_aed_to_ngn")] decimal FxRateAedToNgn = 0,
    [property: JsonPropertyName("total_duty_aed")] decimal TotalDutyAed = 0,
    [property: JsonPropertyName("total_duty_ngn")] decimal TotalDutyNgn = 0,
    [property: JsonPropertyName("total_vat_aed")] decimal TotalVatAed = 0,
    [property: JsonPropertyName("total_vat_ngn")] decimal TotalVatNgn = 0,
    [property: JsonPropertyName("regulatory_rules")] IReadOnlyList<RegulatoryRuleResultDto>? RegulatoryRules = null,
    [property: JsonPropertyName("supplier_name")] string? SupplierName = null,
    [property: JsonPropertyName("supplier_email")] string? SupplierEmail = null,
    [property: JsonPropertyName("supplier_phone")] string? SupplierPhone = null);
