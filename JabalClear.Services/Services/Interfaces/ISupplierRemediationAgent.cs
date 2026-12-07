using JabalClear.Shared.Dtos;
using JabalClear.Shared.Models;

namespace JabalClear.Services.Services.Interfaces;

public interface ISupplierRemediationAgent : ITradeAgent
{
    Task<SupplierNoticeDraftDto?> DraftAsync(
        ComplianceAuditReportDto report,
        CancellationToken cancellationToken = default);

    Task<ServiceResult> ApproveAndDispatchAsync(
        Guid remediationId,
        string approvedBy,
        CancellationToken cancellationToken = default);
}
