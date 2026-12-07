using JabalClear.Shared.Dtos;

namespace JabalClear.Services.Services.Interfaces;

public interface IParseDocumentVisionTool
{
    Task<ParsedDocumentDto> ParseAsync(
        ShipmentDocumentUploadDto document,
        CancellationToken cancellationToken = default);
}
