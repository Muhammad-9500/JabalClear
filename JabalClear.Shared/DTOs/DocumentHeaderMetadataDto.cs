using System.Text.Json.Serialization;

namespace JabalClear.Shared.Dtos;

public sealed record DocumentHeaderMetadataDto(
    [property: JsonPropertyName("supplier_trn")] string? SupplierTrn = null,
    [property: JsonPropertyName("invoice_number")] string? InvoiceNumber = null,
    [property: JsonPropertyName("currency")] string? Currency = null,
    [property: JsonPropertyName("total_value")] decimal? TotalValue = null,
    [property: JsonPropertyName("incoterms")] string? Incoterms = null);
