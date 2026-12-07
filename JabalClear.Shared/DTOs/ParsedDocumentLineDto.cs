using System.Text.Json.Serialization;

namespace JabalClear.Shared.Dtos;

public sealed record ParsedDocumentLineDto(
    [property: JsonPropertyName("description")] string Description,
    [property: JsonPropertyName("quantity")] decimal Quantity,
    [property: JsonPropertyName("net_weight_kg")] decimal? NetWeightKg = null,
    [property: JsonPropertyName("gross_weight_kg")] decimal? GrossWeightKg = null,
    [property: JsonPropertyName("value")] decimal? Value = null,
    [property: JsonPropertyName("cartons")] decimal? Cartons = null);
