using System.Text.Json.Serialization;
using JabalClear.Data.Enums;

namespace JabalClear.Shared.Dtos;

public sealed record ComplianceFindingDto(
    [property: JsonPropertyName("item_id")] Guid? ItemId,
    [property: JsonPropertyName("severity")] SeverityRating Severity,
    [property: JsonPropertyName("rule")] string Rule,
    [property: JsonPropertyName("message")] string Message,
    [property: JsonPropertyName("legal_citation")] string? LegalCitation,
    [property: JsonPropertyName("required_permits")] IReadOnlyList<string> RequiredPermits);
