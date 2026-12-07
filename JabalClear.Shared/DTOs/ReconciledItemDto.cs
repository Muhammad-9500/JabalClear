using System.Text.Json.Serialization;

namespace JabalClear.Shared.Dtos;

public sealed record ReconciledItemDto(
    [property: JsonPropertyName("item_id")] Guid ItemId,
    [property: JsonPropertyName("raw_description")] string RawDescription,
    [property: JsonPropertyName("normalized_description")] string NormalizedDescription,
    [property: JsonPropertyName("quantity")] decimal Quantity,
    [property: JsonPropertyName("unit_weight_kg")] decimal? UnitWeightKg,
    [property: JsonPropertyName("total_weight_kg")] decimal? TotalWeightKg,
    [property: JsonPropertyName("fob_value")] decimal? FobValue,
    [property: JsonPropertyName("discrepancy_flag")] bool DiscrepancyFlag,
    [property: JsonPropertyName("discrepancy_reason")] string? DiscrepancyReason);
