using JabalClear.Shared.Dtos;

namespace JabalClear.Services.Services.Interfaces;

public interface IReconcileQuantitiesTool
{
    IReadOnlyList<ReconciledItemDto> Reconcile(
        IReadOnlyList<ParsedDocumentLineDto> invoiceLines,
        IReadOnlyList<ParsedDocumentLineDto> packingLines);
}
