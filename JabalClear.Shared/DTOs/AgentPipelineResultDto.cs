using System.Text.Json.Serialization;

namespace JabalClear.Shared.Dtos;

public sealed record AgentPipelineResultDto(
    [property: JsonPropertyName("shipment_id")] Guid ShipmentId,
    [property: JsonPropertyName("manifest")] ReconciledManifestDto Manifest,
    [property: JsonPropertyName("audit_report")] ComplianceAuditReportDto AuditReport,
    [property: JsonPropertyName("notice_draft")] SupplierNoticeDraftDto? NoticeDraft);
