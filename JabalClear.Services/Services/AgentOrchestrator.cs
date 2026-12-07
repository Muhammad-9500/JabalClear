using System.Diagnostics;
using System.Text.Json;
using System.Text.Json.Serialization;
using JabalClear.Data.EF;
using JabalClear.Data.Enums;
using JabalClear.Services.Services.Interfaces;
using JabalClear.Shared.Dtos;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace JabalClear.Services.Services;

public sealed class AgentOrchestrator : TradeAgent, IAgentOrchestrator
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNameCaseInsensitive = true,
        Converters = { new JsonStringEnumConverter() }
    };

    private readonly AppDbContext _db;
    private readonly IVisionReconciliationAgent _visionAgent;
    private readonly IDualTariffComplianceAgent _complianceAgent;
    private readonly ISupplierRemediationAgent _remediationAgent;
    private readonly ILogger<AgentOrchestrator> _logger;

    public AgentOrchestrator(
        AppDbContext db,
        IVisionReconciliationAgent visionAgent,
        IDualTariffComplianceAgent complianceAgent,
        ISupplierRemediationAgent remediationAgent,
        ILogger<AgentOrchestrator> logger)
    {
        _db = db;
        _visionAgent = visionAgent;
        _complianceAgent = complianceAgent;
        _remediationAgent = remediationAgent;
        _logger = logger;
    }

    public override string Name => "AgentOrchestrator";

    public async Task<AgentPipelineResultDto> ProcessAsync(
        ShipmentUploadDto shipment,
        CancellationToken cancellationToken = default)
    {
        var started = Stopwatch.GetTimestamp();
        var shipmentEntity = await _db.Shipments
            .SingleOrDefaultAsync(x => x.Id == shipment.ShipmentId, cancellationToken)
            ?? throw new InvalidOperationException($"Shipment '{shipment.ShipmentId}' was not found before orchestration.");

        try
        {
            shipmentEntity.Status = ShipmentStatus.Processing;
            await _db.SaveChangesAsync(cancellationToken);

            var manifest = await _visionAgent.ReconcileAsync(shipment, cancellationToken);
            var auditReport = await _complianceAgent.AuditAsync(manifest, cancellationToken);
            var noticeDraft = await _remediationAgent.DraftAsync(auditReport, cancellationToken);

            var result = new AgentPipelineResultDto(shipment.ShipmentId, manifest, auditReport, noticeDraft);
            _db.AgentExecutionLogs.Add(new JabalClear.Data.Entities.AgentExecutionLog
            {
                ShipmentId = shipment.ShipmentId,
                AgentName = Name,
                StepAction = "pipeline_completed",
                InputPayload = JsonDocument.Parse(JsonSerializer.Serialize(shipment, JsonOptions)),
                OutputPayload = JsonDocument.Parse(JsonSerializer.Serialize(result, JsonOptions)),
                ExecutionMs = ElapsedMilliseconds(started),
                CreatedAt = DateTime.UtcNow
            });
            await _db.SaveChangesAsync(cancellationToken);
            return result;
        }
        catch (Exception exception)
        {
            shipmentEntity.Status = ShipmentStatus.Failed;
            await _db.SaveChangesAsync(CancellationToken.None);
            _logger.LogError(exception, "Agent pipeline failed for shipment {ShipmentId}.", shipment.ShipmentId);
            throw;
        }
    }

    private static int ElapsedMilliseconds(long started)
        => (int)Math.Min(int.MaxValue, Stopwatch.GetElapsedTime(started).TotalMilliseconds);
}
