using System.Text.Json.Serialization;
using JabalClear.Data.Enums;

namespace JabalClear.Shared.Dtos;

public sealed record ParsedDocumentDto(
    [property: JsonPropertyName("document_type")] DocumentType DocumentType,
    [property: JsonPropertyName("file_name")] string FileName,
    [property: JsonPropertyName("extracted_text")] string ExtractedText,
    [property: JsonPropertyName("header")] DocumentHeaderMetadataDto Header,
    [property: JsonPropertyName("lines")] IReadOnlyList<ParsedDocumentLineDto> Lines,
    [property: JsonPropertyName("ocr_used")] bool OcrUsed);
