using System.Text.Json.Serialization;

namespace JabalClear.Shared.Dtos;

public sealed record ComplianceClassificationDto(
    [property: JsonPropertyName("item_id")] Guid ItemId,
    [property: JsonPropertyName("gcc_hs_code")] string GccHsCode,
    [property: JsonPropertyName("destination_cet_hs_code")] string DestinationCetHsCode,
    [property: JsonPropertyName("confidence_score")] decimal ConfidenceScore,
    [property: JsonPropertyName("duty_rate_pct")] decimal DutyRatePct,
    [property: JsonPropertyName("estimated_duty_aed")] decimal EstimatedDutyAed,
    [property: JsonPropertyName("estimated_duty_local")] decimal EstimatedDutyLocal,
    [property: JsonPropertyName("vat_rate_pct")] decimal VatRatePct = 0,
    [property: JsonPropertyName("estimated_vat_aed")] decimal EstimatedVatAed = 0,
    [property: JsonPropertyName("estimated_vat_local")] decimal EstimatedVatLocal = 0,
    [property: JsonPropertyName("required_permits")] IReadOnlyList<string>? RequiredPermits = null,
    [property: JsonPropertyName("legal_citation")] string? LegalCitation = null,
    [property: JsonPropertyName("gcc_duty_rate_pct")] decimal GccDutyRatePct = 0,
    [property: JsonPropertyName("nigeria_duty_rate_pct")] decimal NigeriaDutyRatePct = 0);
