using JabalClear.Shared.Dtos;

namespace JabalClear.Services.Services.Interfaces;

public interface IVisionReconciliationAgent : ITradeAgent
{
    Task<ReconciledManifestDto> ReconcileAsync(
        ShipmentUploadDto shipment,
        CancellationToken cancellationToken = default);
}
