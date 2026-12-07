using System.Text.Json;
using System.Text.Json.Serialization;
using JabalClear.Data.EF;
using JabalClear.Data.Entities;
using JabalClear.Data.Enums;
using JabalClear.Models;
using JabalClear.Services.Services.Interfaces;
using JabalClear.Shared.Dtos;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace JabalClear.Controllers;

public sealed class ShipmentsController : Controller
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNameCaseInsensitive = true,
        Converters = { new JsonStringEnumConverter() }
    };

    private readonly AppDbContext _db;
    private readonly IAgentOrchestrator _orchestrator;
    private readonly IGoldenDemoSeeder _demoSeeder;
    private readonly ISupplierRemediationAgent _remediationAgent;
    private readonly ILogger<ShipmentsController> _logger;

    public ShipmentsController(
        AppDbContext db,
        IAgentOrchestrator orchestrator,
        IGoldenDemoSeeder demoSeeder,
        ISupplierRemediationAgent remediationAgent,
        ILogger<ShipmentsController> logger)
    {
        _db = db;
        _orchestrator = orchestrator;
        _demoSeeder = demoSeeder;
        _remediationAgent = remediationAgent;
        _logger = logger;
    }

    [HttpGet]
    public async Task<IActionResult> Index(CancellationToken cancellationToken)
    {
        var shipments = await _db.Shipments
            .AsNoTracking()
            .Include(x => x.Documents)
            .OrderByDescending(x => x.CreatedAt)
            .ToListAsync(cancellationToken);
        var shipmentIds = shipments.Select(x => x.Id).ToArray();

        var dutyRows = await _db.TariffClassifications
            .AsNoTracking()
            .Where(x => shipmentIds.Contains(x.ReconciledItem.ShipmentId))
            .Select(x => new
            {
                ShipmentId = x.ReconciledItem.ShipmentId,
                x.EstimatedDutyAed,
                x.EstimatedDutyLocal
            })
            .ToListAsync(cancellationToken);
        var logs = await _db.AgentExecutionLogs
            .AsNoTracking()
            .Where(x => shipmentIds.Contains(x.ShipmentId))
            .Select(x => new { x.ShipmentId, x.AgentName, x.StepAction, x.OutputPayload, x.CreatedAt })
            .ToListAsync(cancellationToken);
        var remediations = await _db.RemediationActions
            .AsNoTracking()
            .Where(x => shipmentIds.Contains(x.ShipmentId))
            .Select(x => new { x.ShipmentId, x.ApprovalStatus })
            .ToListAsync(cancellationToken);

        var rows = shipments.Select(shipment =>
        {
            var shipmentLogs = logs.Where(x => x.ShipmentId == shipment.Id).ToArray();
            var report = shipmentLogs
                .Where(x => x.AgentName == "DualTariffComplianceAgent" && x.OutputPayload is not null)
                .OrderByDescending(x => x.CreatedAt)
                .Select(x => Deserialize<ComplianceAuditReportDto>(x.OutputPayload!))
                .FirstOrDefault(x => x is not null);
            var actionStatus = remediations.Where(x => x.ShipmentId == shipment.Id).Select(x => (ApprovalStatus?)x.ApprovalStatus).ToArray();
            var duties = dutyRows.Where(x => x.ShipmentId == shipment.Id);

            return new ShipmentListItemViewModel
            {
                Id = shipment.Id,
                Route = $"{shipment.OriginHub} → {shipment.DestinationPort}",
                SupplierName = FindDocumentValue(shipment.Documents, "supplier_name") ?? "Supplier contact pending",
                Currency = shipment.Currency,
                InvoiceValue = shipment.TotalInvoiceValue,
                DisplayStatus = GetDisplayStatus(shipment.Status, shipmentLogs, actionStatus),
                EstimatedDutyAed = duties.Sum(x => x.EstimatedDutyAed),
                EstimatedDutyNgn = duties.Sum(x => x.EstimatedDutyLocal),
                CreatedAt = shipment.CreatedAt
            };
        }).ToArray();

        var latestReports = logs
            .Where(x => x.AgentName == "DualTariffComplianceAgent" && x.OutputPayload is not null)
            .GroupBy(x => x.ShipmentId)
            .Select(x => x.OrderByDescending(y => y.CreatedAt).Select(y => Deserialize<ComplianceAuditReportDto>(y.OutputPayload!)).FirstOrDefault())
            .Where(x => x is not null)
            .ToArray();

        return View(new ShipmentListViewModel
        {
            Shipments = rows,
            TotalDutyAed = rows.Sum(x => x.EstimatedDutyAed),
            TotalDutyNgn = rows.Sum(x => x.EstimatedDutyNgn),
            AwaitingApprovalCount = rows.Count(x => x.DisplayStatus == "AwaitingApproval"),
            CriticalCount = latestReports.Count(x => x!.OverallSeverity == SeverityRating.Critical)
        });
    }

    [HttpGet]
    public IActionResult Create() => View(new ShipmentUploadViewModel());

    [HttpPost]
    [ValidateAntiForgeryToken]
    [RequestSizeLimit(50_000_000)]
    public async Task<IActionResult> Create(ShipmentUploadViewModel model, CancellationToken cancellationToken)
    {
        if (model.InvoiceFile is null)
            ModelState.AddModelError(nameof(model.InvoiceFile), "Commercial invoice is required.");
        if (model.PackingListFile is null)
            ModelState.AddModelError(nameof(model.PackingListFile), "Packing list is required.");

        if (!ModelState.IsValid)
            return View(model);

        var shipmentId = Guid.NewGuid();
        var shipment = new Shipment
        {
            Id = shipmentId,
            OriginHub = model.OriginHub.Trim(),
            DestinationCountry = "Nigeria",
            DestinationPort = model.DestinationPort.Trim(),
            Incoterms = model.Incoterms.Trim().ToUpperInvariant(),
            TotalInvoiceValue = model.TotalInvoiceValue,
            Currency = model.Currency.Trim().ToUpperInvariant(),
            Status = ShipmentStatus.Ingested
        };
        _db.Shipments.Add(shipment);
        await _db.SaveChangesAsync(cancellationToken);

        try
        {
            var packet = new ShipmentUploadDto(
                shipmentId,
                shipment.OriginHub,
                shipment.DestinationCountry,
                shipment.DestinationPort,
                shipment.Incoterms,
                shipment.TotalInvoiceValue,
                shipment.Currency,
                [
                    await BuildDocumentAsync(model.InvoiceFile!, DocumentType.Invoice, shipmentId, model, cancellationToken),
                    await BuildDocumentAsync(model.PackingListFile!, DocumentType.PackingList, shipmentId, model, cancellationToken)
                ],
                model.SupplierName,
                model.SupplierEmail,
                model.SupplierPhone);

            await _orchestrator.ProcessAsync(packet, cancellationToken);
        }
        catch (Exception exception)
        {
            _logger.LogError(exception, "Shipment upload processing failed for {ShipmentId}.", shipmentId);
            TempData["Error"] = "The shipment could not be fully processed. Review its dossier and execution history.";
        }

        return RedirectToAction(nameof(Details), new { id = shipmentId });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Demo(CancellationToken cancellationToken)
    {
        try
        {
            var packet = await _demoSeeder.SeedAsync(cancellationToken);
            await _orchestrator.ProcessAsync(packet, cancellationToken);
            return RedirectToAction(nameof(Details), new { id = packet.ShipmentId });
        }
        catch (Exception exception)
        {
            _logger.LogError(exception, "Golden demo processing failed.");
            TempData["Error"] = "The golden demo could not be processed.";
            return RedirectToAction(nameof(Index));
        }
    }

    [HttpGet("Shipments/Details/{id:guid}")]
    public async Task<IActionResult> Details(Guid id, CancellationToken cancellationToken)
    {
        var shipment = await _db.Shipments
            .AsNoTracking()
            .AsSplitQuery()
            .Include(x => x.Documents)
            .Include(x => x.ReconciledItems)
                .ThenInclude(x => x.TariffClassifications)
            .Include(x => x.RemediationActions)
            .SingleOrDefaultAsync(x => x.Id == id, cancellationToken);
        if (shipment is null)
            return NotFound();

        var logs = await _db.AgentExecutionLogs
            .AsNoTracking()
            .Where(x => x.ShipmentId == id)
            .OrderBy(x => x.CreatedAt)
            .ToListAsync(cancellationToken);
        var report = logs
            .Where(x => x.AgentName == "DualTariffComplianceAgent" && x.OutputPayload is not null)
            .OrderByDescending(x => x.CreatedAt)
            .Select(x => Deserialize<ComplianceAuditReportDto>(x.OutputPayload!))
            .FirstOrDefault(x => x is not null);
        var remediation = shipment.RemediationActions.OrderByDescending(x => x.SentAt ?? DateTime.MinValue).FirstOrDefault();

        return View(new ShipmentDetailsViewModel
        {
            ShipmentId = shipment.Id,
            OriginHub = shipment.OriginHub,
            DestinationCountry = shipment.DestinationCountry,
            DestinationPort = shipment.DestinationPort,
            Incoterms = shipment.Incoterms,
            Currency = shipment.Currency,
            InvoiceValue = shipment.TotalInvoiceValue,
            CreatedAt = shipment.CreatedAt,
            DisplayStatus = GetDisplayStatus(shipment.Status, logs.Select(x => new { x.AgentName, x.StepAction }).ToArray(), shipment.RemediationActions.Select(x => (ApprovalStatus?)x.ApprovalStatus).ToArray()),
            SupplierName = report?.SupplierName ?? FindDocumentValue(shipment.Documents, "supplier_name"),
            SupplierEmail = report?.SupplierEmail ?? FindDocumentValue(shipment.Documents, "supplier_email"),
            InvoiceHeader = FindDocumentHeader(shipment.Documents, DocumentType.Invoice),
            PackingListHeader = FindDocumentHeader(shipment.Documents, DocumentType.PackingList),
            Audit = MapAudit(report),
            Items = shipment.ReconciledItems.OrderBy(x => x.RawDescription).Select(item => new ReconciledItemViewModel
            {
                Id = item.Id,
                Description = item.RawDescription,
                NormalizedDescription = item.NormalizedDescription,
                Quantity = item.Quantity,
                TotalWeightKg = item.TotalWeightKg,
                FobValue = item.FobValue,
                HasDiscrepancy = item.DiscrepancyFlag,
                DiscrepancyReason = item.DiscrepancyReason,
                Classifications = report?.Classifications.Where(x => x.ItemId == item.Id).Select(MapClassification).ToArray() ?? []
            }).ToArray(),
            Timeline = logs.Select(x => new ExecutionLogEntryViewModel
            {
                AgentName = x.AgentName,
                StepAction = x.StepAction,
                ExecutionMs = x.ExecutionMs,
                CreatedAt = x.CreatedAt
            }).ToArray(),
            Remediation = remediation is null ? null : MapRemediation(remediation)
        });
    }

    [HttpPost("Shipments/ApproveRemediation")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ApproveRemediation(
        Guid remediationId,
        string approvedBy,
        string? englishBody,
        string? arabicBody,
        CancellationToken cancellationToken)
    {
        var shipmentId = await _db.RemediationActions
            .Where(x => x.Id == remediationId)
            .Select(x => x.ShipmentId)
            .SingleOrDefaultAsync(cancellationToken);
        if (shipmentId == Guid.Empty)
            return NotFound();

        var action = await _db.RemediationActions
            .SingleOrDefaultAsync(x => x.Id == remediationId, cancellationToken);
        if (action is null)
            return NotFound();

        if (action.ApprovalStatus == ApprovalStatus.Pending &&
            (!string.IsNullOrWhiteSpace(englishBody) || !string.IsNullOrWhiteSpace(arabicBody)))
        {
            var currentParts = action.DraftBody.Split("\n\n----------------------------------------\n\n", 2, StringSplitOptions.None);
            var editedEnglish = string.IsNullOrWhiteSpace(englishBody) ? currentParts.ElementAtOrDefault(0) : englishBody.Trim();
            var editedArabic = string.IsNullOrWhiteSpace(arabicBody) ? currentParts.ElementAtOrDefault(1) : arabicBody.Trim();
            action.DraftBody = string.Join("\n\n----------------------------------------\n\n", editedEnglish, editedArabic);
            await _db.SaveChangesAsync(cancellationToken);
        }

        var result = await _remediationAgent.ApproveAndDispatchAsync(remediationId, approvedBy, cancellationToken);
        TempData[result.Success ? "Success" : "Error"] = result.Success ? result.Message : result.Error;
        return RedirectToAction(nameof(Details), new { id = shipmentId });
    }

    // Backward-compatible aliases for the earlier Phase 3 route names.
    [HttpPost]
    [ValidateAntiForgeryToken]
    public Task<IActionResult> Upload(ShipmentUploadViewModel model, CancellationToken cancellationToken)
        => Create(model, cancellationToken);

    [HttpGet]
    public IActionResult Dashboard(Guid id) => RedirectToAction(nameof(Details), new { id });

    [HttpGet]
    public IActionResult Remediation(Guid id) => RedirectToAction(nameof(Details), new { id });

    [HttpPost]
    [ValidateAntiForgeryToken]
    public Task<IActionResult> Approve(Guid id, string approvedBy, CancellationToken cancellationToken)
        => ApproveRemediation(id, approvedBy, null, null, cancellationToken);

    [HttpGet]
    public async Task<IActionResult> History(Guid id, CancellationToken cancellationToken)
    {
        if (!await _db.Shipments.AnyAsync(x => x.Id == id, cancellationToken))
            return NotFound();
        var entries = await _db.AgentExecutionLogs.AsNoTracking().Where(x => x.ShipmentId == id).OrderByDescending(x => x.CreatedAt).Select(x => new ExecutionLogEntryViewModel
        {
            AgentName = x.AgentName,
            StepAction = x.StepAction,
            ExecutionMs = x.ExecutionMs,
            CreatedAt = x.CreatedAt
        }).ToListAsync(cancellationToken);
        return View(new ExecutionHistoryViewModel { ShipmentId = id, Entries = entries });
    }

    private async Task<ShipmentDocumentUploadDto> BuildDocumentAsync(IFormFile file, DocumentType type, Guid shipmentId, ShipmentUploadViewModel model, CancellationToken cancellationToken)
    {
        if (file.Length > 50_000_000)
            throw new InvalidOperationException("Uploaded files must not exceed 50 MB.");
        await using var stream = new MemoryStream();
        await file.CopyToAsync(stream, cancellationToken);
        var metadata = new Dictionary<string, object?>
        {
            ["supplier_name"] = model.SupplierName,
            ["supplier_email"] = model.SupplierEmail,
            ["supplier_phone"] = model.SupplierPhone
        };
        return new ShipmentDocumentUploadDto(type, $"inline://{shipmentId}/{Uri.EscapeDataString(file.FileName)}", metadata, file.FileName, string.IsNullOrWhiteSpace(file.ContentType) ? "application/octet-stream" : file.ContentType, Convert.ToBase64String(stream.ToArray()));
    }

    private static string GetDisplayStatus(ShipmentStatus status, IEnumerable<dynamic> logs, IEnumerable<ApprovalStatus?> remediationStatuses)
    {
        if (remediationStatuses.Any(x => x == ApprovalStatus.Sent)) return "Approved";
        if (status == ShipmentStatus.AwaitingApproval) return "AwaitingApproval";
        if (logs.Any(x => x.AgentName == "DualTariffComplianceAgent")) return "Audited";
        if (logs.Any(x => x.AgentName == "VisionReconciliationAgent")) return "Reconciled";
        if (status == ShipmentStatus.Completed) return "Approved";
        return status.ToString();
    }

    private static ComplianceDashboardViewModel MapAudit(ComplianceAuditReportDto? report)
        => report is null ? new ComplianceDashboardViewModel() : new ComplianceDashboardViewModel
        {
            OverallSeverity = report.OverallSeverity,
            RequiresHumanApproval = report.RequiresHumanApproval,
            FxRateAedToNgn = report.FxRateAedToNgn,
            TotalDutyAed = report.TotalDutyAed,
            TotalDutyNgn = report.TotalDutyNgn,
            TotalVatAed = report.TotalVatAed,
            TotalVatNgn = report.TotalVatNgn,
            Findings = report.Findings.Select(x => new ComplianceFindingViewModel { ItemId = x.ItemId, Severity = x.Severity, Rule = x.Rule, Message = x.Message, LegalCitation = x.LegalCitation }).ToArray(),
            RegulatoryRules = (report.RegulatoryRules ?? []).Select(x => new RegulatoryRuleViewModel { RuleName = x.RuleName, IsRequired = x.IsRequired, IsSatisfied = x.IsSatisfied, Severity = x.Severity, Message = x.Message, LegalCitation = x.LegalCitation }).ToArray()
        };

    private static TariffClassificationViewModel MapClassification(ComplianceClassificationDto x)
        => new() { GccHsCode = x.GccHsCode, NigeriaHsCode = x.DestinationCetHsCode, ConfidenceScore = x.ConfidenceScore, GccDutyRatePct = x.GccDutyRatePct, NigeriaDutyRatePct = x.NigeriaDutyRatePct, EstimatedDutyAed = x.EstimatedDutyAed, EstimatedDutyNgn = x.EstimatedDutyLocal, EstimatedVatAed = x.EstimatedVatAed, EstimatedVatNgn = x.EstimatedVatLocal, Permits = string.Join(", ", x.RequiredPermits ?? []), LegalCitation = x.LegalCitation };

    private static RemediationPreviewViewModel MapRemediation(RemediationAction action)
    {
        var parts = action.DraftBody.Split("\n\n----------------------------------------\n\n", 2, StringSplitOptions.None);
        return new RemediationPreviewViewModel { RemediationId = action.Id, ShipmentId = action.ShipmentId, Status = action.ApprovalStatus, Recipient = action.Recipient, Subject = action.DraftSubject, EnglishBody = parts.ElementAtOrDefault(0) ?? action.DraftBody, ArabicBody = parts.ElementAtOrDefault(1) ?? string.Empty };
    }

    private static string? FindDocumentValue(IEnumerable<ShipmentDocument> documents, string key)
        => documents.SelectMany(x => new[] { x.Metadata, x.RawOcrJson }).Where(x => x is not null && x.RootElement.ValueKind == JsonValueKind.Object).Select(x => x!.RootElement).Where(x => x.TryGetProperty(key, out _)).Select(x => x.GetProperty(key).GetString()).FirstOrDefault(x => !string.IsNullOrWhiteSpace(x));

    private static DocumentHeaderMetadataDto? FindDocumentHeader(IEnumerable<ShipmentDocument> documents, DocumentType type)
    {
        var payload = documents.FirstOrDefault(x => x.DocType == type)?.RawOcrJson?.RootElement;
        if (payload is null || payload.Value.ValueKind != JsonValueKind.Object)
            return null;

        var root = payload.Value;
        if (root.TryGetProperty("parsed", out var parsed))
            root = parsed;
        if (!root.TryGetProperty("header", out var header))
            return null;
        return JsonSerializer.Deserialize<DocumentHeaderMetadataDto>(header.GetRawText(), JsonOptions);
    }

    private static T? Deserialize<T>(JsonDocument payload) where T : class
        => JsonSerializer.Deserialize<T>(payload.RootElement.GetRawText(), JsonOptions);
}
