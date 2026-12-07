using JabalClear.Shared.Dtos;

namespace JabalClear.Services.Services.Interfaces;

public interface IDualTariffComplianceAgent : ITradeAgent
{
    Task<ComplianceAuditReportDto> AuditAsync(
        ReconciledManifestDto manifest,
        CancellationToken cancellationToken = default);
}
