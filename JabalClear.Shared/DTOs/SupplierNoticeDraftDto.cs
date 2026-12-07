using System.Text.Json.Serialization;
using JabalClear.Data.Enums;

namespace JabalClear.Shared.Dtos;

public sealed record SupplierNoticeDraftDto(
    [property: JsonPropertyName("shipment_id")] Guid ShipmentId,
    [property: JsonPropertyName("channel")] RemediationChannel Channel,
    [property: JsonPropertyName("recipient")] string Recipient,
    [property: JsonPropertyName("subject")] string Subject,
    [property: JsonPropertyName("body")] string Body,
    [property: JsonPropertyName("approval_status")] ApprovalStatus ApprovalStatus,
    [property: JsonPropertyName("english_body")] string? EnglishBody = null,
    [property: JsonPropertyName("arabic_body")] string? ArabicBody = null,
    [property: JsonPropertyName("remediation_id")] Guid? RemediationId = null);
