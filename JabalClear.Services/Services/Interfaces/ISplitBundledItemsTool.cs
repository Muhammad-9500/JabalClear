using JabalClear.Shared.Dtos;

namespace JabalClear.Services.Services.Interfaces;

public interface ISplitBundledItemsTool
{
    IReadOnlyList<ParsedDocumentLineDto> Split(IReadOnlyList<ParsedDocumentLineDto> lines);
}
