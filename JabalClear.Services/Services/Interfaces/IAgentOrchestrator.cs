using JabalClear.Shared.Dtos;

namespace JabalClear.Services.Services.Interfaces;

public interface IAgentOrchestrator : ITradeAgent
{
    Task<AgentPipelineResultDto> ProcessAsync(
        ShipmentUploadDto shipment,
        CancellationToken cancellationToken = default);
}
