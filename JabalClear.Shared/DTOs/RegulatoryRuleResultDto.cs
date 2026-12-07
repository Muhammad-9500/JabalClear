using System.Text.Json.Serialization;
using JabalClear.Data.Enums;

namespace JabalClear.Shared.Dtos;

public sealed record RegulatoryRuleResultDto(
    [property: JsonPropertyName("rule_name")] string RuleName,
    [property: JsonPropertyName("is_required")] bool IsRequired,
    [property: JsonPropertyName("is_satisfied")] bool IsSatisfied,
    [property: JsonPropertyName("severity")] SeverityRating Severity,
    [property: JsonPropertyName("message")] string Message,
    [property: JsonPropertyName("legal_citation")] string? LegalCitation);
