using System.Text.Json.Serialization;
using JabalClear.Data.Enums;

namespace JabalClear.Shared.Dtos;

public sealed record ShipmentDocumentUploadDto(
    [property: JsonPropertyName("document_type")] DocumentType DocumentType,
    [property: JsonPropertyName("file_url")] string FileUrl,
    [property: JsonPropertyName("metadata")] IReadOnlyDictionary<string, object?>? Metadata = null,
    [property: JsonPropertyName("file_name")] string? FileName = null,
    [property: JsonPropertyName("content_type")] string? ContentType = null,
    [property: JsonPropertyName("content_base64")] string? ContentBase64 = null,
    [property: JsonPropertyName("text_content")] string? TextContent = null);
