using System.Text.Json.Serialization;

namespace JabalClear.Shared.Dtos;

public sealed record ShipmentUploadDto(
    [property: JsonPropertyName("shipment_id")] Guid ShipmentId,
    [property: JsonPropertyName("origin_hub")] string OriginHub,
    [property: JsonPropertyName("destination_country")] string DestinationCountry,
    [property: JsonPropertyName("destination_port")] string DestinationPort,
    [property: JsonPropertyName("incoterms")] string Incoterms,
    [property: JsonPropertyName("total_invoice_value")] decimal TotalInvoiceValue,
    [property: JsonPropertyName("currency")] string Currency,
    [property: JsonPropertyName("documents")] IReadOnlyList<ShipmentDocumentUploadDto> Documents,
    [property: JsonPropertyName("supplier_name")] string? SupplierName = null,
    [property: JsonPropertyName("supplier_email")] string? SupplierEmail = null,
    [property: JsonPropertyName("supplier_phone")] string? SupplierPhone = null);
