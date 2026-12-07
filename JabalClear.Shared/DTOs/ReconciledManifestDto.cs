using System.Text.Json.Serialization;

namespace JabalClear.Shared.Dtos;

public sealed record ReconciledManifestDto(
    [property: JsonPropertyName("shipment_id")] Guid ShipmentId,
    [property: JsonPropertyName("items")] IReadOnlyList<ReconciledItemDto> Items,
    [property: JsonPropertyName("has_discrepancies")] bool HasDiscrepancies,
    [property: JsonPropertyName("invoice_header")] DocumentHeaderMetadataDto? InvoiceHeader = null,
    [property: JsonPropertyName("packing_list_header")] DocumentHeaderMetadataDto? PackingListHeader = null);
