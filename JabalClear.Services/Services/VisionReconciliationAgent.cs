using System.Diagnostics;
using System.Text.Json;
using System.Text.Json.Serialization;
using JabalClear.Data.EF;
using JabalClear.Data.Entities;
using JabalClear.Data.Enums;
using JabalClear.Services.Services.Interfaces;
using JabalClear.Shared.Dtos;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace JabalClear.Services.Services;

public sealed class VisionReconciliationAgent : TradeAgent, IVisionReconciliationAgent
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNameCaseInsensitive = true,
        Converters = { new JsonStringEnumConverter() }
    };

    private readonly AppDbContext _db;
    private readonly IAiRuntimeService _aiRuntime;
    private readonly IParseDocumentVisionTool _parser;
    private readonly ISplitBundledItemsTool _splitter;
    private readonly IReconcileQuantitiesTool _reconciler;
    private readonly ILogger<VisionReconciliationAgent> _logger;

    public VisionReconciliationAgent(
        AppDbContext db,
        IAiRuntimeService aiRuntime,
        IParseDocumentVisionTool parser,
        ISplitBundledItemsTool splitter,
        IReconcileQuantitiesTool reconciler,
        ILogger<VisionReconciliationAgent> logger)
    {
        _db = db;
        _aiRuntime = aiRuntime;
        _parser = parser;
        _splitter = splitter;
        _reconciler = reconciler;
        _logger = logger;
    }

    public override string Name => "VisionReconciliationAgent";

    public async Task<ReconciledManifestDto> ReconcileAsync(ShipmentUploadDto shipment, CancellationToken cancellationToken = default)
    {
        var started = Stopwatch.GetTimestamp();

        try
        {
            var shipmentEntity = await _db.Shipments.SingleOrDefaultAsync(x => x.Id == shipment.ShipmentId, cancellationToken)
                ?? throw new InvalidOperationException($"Shipment '{shipment.ShipmentId}' was not found before reconciliation.");

            var parsedDocuments = new List<ParsedDocumentDto>();
            foreach (var document in shipment.Documents)
            {
                cancellationToken.ThrowIfCancellationRequested();
                parsedDocuments.Add(await _parser.ParseAsync(document, cancellationToken));
            }

            await PersistDocumentsAsync(shipment, parsedDocuments, cancellationToken);

            var invoiceDocuments = parsedDocuments.Where(x => x.DocumentType == DocumentType.Invoice).ToArray();
            var packingDocuments = parsedDocuments.Where(x => x.DocumentType == DocumentType.PackingList).ToArray();
            var invoiceLines = _splitter.Split(invoiceDocuments.SelectMany(x => x.Lines).ToArray());
            var packingLines = _splitter.Split(packingDocuments.SelectMany(x => x.Lines).ToArray());
            if (invoiceLines.Count == 0)
                invoiceLines = _splitter.Split(parsedDocuments.SelectMany(x => x.Lines).ToArray());

            var items = _reconciler.Reconcile(invoiceLines, packingLines).ToList();
            if (items.Count == 0)
            {
                items.Add(new ReconciledItemDto(Guid.NewGuid(), "Unparsed shipment contents", "unparsed shipment contents", 0, null, null, null, true,
                    "No structured line items were found in the supplied documents."));
            }

            var invoiceHeader = MergeHeaders(invoiceDocuments.Select(x => x.Header), shipment);
            var packingHeader = packingDocuments.Select(x => x.Header).FirstOrDefault();
            shipmentEntity.Currency = invoiceHeader.Currency ?? shipment.Currency;
            shipmentEntity.TotalInvoiceValue = invoiceHeader.TotalValue ?? shipment.TotalInvoiceValue;
            shipmentEntity.Incoterms = invoiceHeader.Incoterms ?? shipment.Incoterms;
            await _db.SaveChangesAsync(cancellationToken);

            var manifest = new ReconciledManifestDto(shipment.ShipmentId, items, items.Any(x => x.DiscrepancyFlag), invoiceHeader, packingHeader);
            await ReplaceReconciledItemsAsync(manifest, cancellationToken);
            await WriteExecutionLogAsync(shipment, manifest, parsedDocuments, started, cancellationToken);
            return manifest;
        }
        catch (Exception exception)
        {
            _logger.LogError(exception, "Vision reconciliation failed for shipment {ShipmentId}.", shipment.ShipmentId);
            await WriteFailureLogAsync(shipment, exception, started);
            throw;
        }
    }

    private async Task PersistDocumentsAsync(ShipmentUploadDto shipment, IReadOnlyList<ParsedDocumentDto> parsedDocuments, CancellationToken cancellationToken)
    {
        var existing = await _db.ShipmentDocuments.Where(x => x.ShipmentId == shipment.ShipmentId).ToListAsync(cancellationToken);
        foreach (var parsed in parsedDocuments)
        {
            var upload = shipment.Documents.FirstOrDefault(x => x.DocumentType == parsed.DocumentType && (x.FileName == parsed.FileName || x.FileUrl == parsed.FileName))
                ?? shipment.Documents.First(x => x.DocumentType == parsed.DocumentType);
            var fileUrl = string.IsNullOrWhiteSpace(upload.FileUrl) ? parsed.FileName : upload.FileUrl;
            var entity = existing.FirstOrDefault(x => x.DocType == parsed.DocumentType && x.FileUrl == fileUrl);
            if (entity is null)
            {
                entity = new ShipmentDocument { ShipmentId = shipment.ShipmentId, DocType = parsed.DocumentType, FileUrl = fileUrl, UploadedAt = DateTime.UtcNow };
                _db.ShipmentDocuments.Add(entity);
            }

            entity.Metadata = upload.Metadata is null ? null : JsonDocument.Parse(JsonSerializer.Serialize(upload.Metadata, JsonOptions));
            entity.RawOcrJson = JsonDocument.Parse(JsonSerializer.Serialize(new
            {
                parsed,
                supplier_name = shipment.SupplierName,
                supplier_email = shipment.SupplierEmail,
                supplier_phone = shipment.SupplierPhone
            }, JsonOptions));
        }
        await _db.SaveChangesAsync(cancellationToken);
    }

    private async Task ReplaceReconciledItemsAsync(ReconciledManifestDto manifest, CancellationToken cancellationToken)
    {
        var existing = await _db.ReconciledItems.Where(x => x.ShipmentId == manifest.ShipmentId).ToListAsync(cancellationToken);
        _db.ReconciledItems.RemoveRange(existing);
        foreach (var item in manifest.Items)
        {
            _db.ReconciledItems.Add(new ReconciledItem
            {
                Id = item.ItemId,
                ShipmentId = manifest.ShipmentId,
                RawDescription = item.RawDescription,
                NormalizedDescription = item.NormalizedDescription,
                Quantity = item.Quantity,
                UnitWeightKg = item.UnitWeightKg,
                TotalWeightKg = item.TotalWeightKg,
                FobValue = item.FobValue,
                DiscrepancyFlag = item.DiscrepancyFlag,
                DiscrepancyReason = item.DiscrepancyReason
            });
        }
        await _db.SaveChangesAsync(cancellationToken);
    }

    private async Task WriteExecutionLogAsync(ShipmentUploadDto shipment, ReconciledManifestDto manifest, IReadOnlyList<ParsedDocumentDto> parsedDocuments, long started, CancellationToken cancellationToken)
    {
        _db.AgentExecutionLogs.Add(new AgentExecutionLog
        {
            ShipmentId = shipment.ShipmentId,
            AgentName = Name,
            StepAction = _aiRuntime.IsMockFallback ? "mock_reconciliation" : "vision_reconciliation",
            InputPayload = JsonDocument.Parse(JsonSerializer.Serialize(new { shipment.ShipmentId, document_count = shipment.Documents.Count, ocr_documents = parsedDocuments.Count(x => x.OcrUsed), mode = _aiRuntime.IsMockFallback ? "MockFallback" : "SemanticKernel" }, JsonOptions)),
            OutputPayload = JsonDocument.Parse(JsonSerializer.Serialize(manifest, JsonOptions)),
            ExecutionMs = ElapsedMilliseconds(started),
            CreatedAt = DateTime.UtcNow
        });
        await _db.SaveChangesAsync(cancellationToken);
    }

    private async Task WriteFailureLogAsync(ShipmentUploadDto shipment, Exception exception, long started)
    {
        try
        {
            _db.AgentExecutionLogs.Add(new AgentExecutionLog
            {
                ShipmentId = shipment.ShipmentId,
                AgentName = Name,
                StepAction = "reconciliation_failed",
                OutputPayload = JsonDocument.Parse(JsonSerializer.Serialize(new { error = exception.Message }, JsonOptions)),
                ExecutionMs = ElapsedMilliseconds(started),
                CreatedAt = DateTime.UtcNow
            });
            await _db.SaveChangesAsync(CancellationToken.None);
        }
        catch (Exception logException)
        {
            _logger.LogWarning(logException, "Unable to write the reconciliation failure log.");
        }
    }

    private static DocumentHeaderMetadataDto MergeHeaders(IEnumerable<DocumentHeaderMetadataDto> headers, ShipmentUploadDto shipment)
    {
        var first = headers.FirstOrDefault() ?? new DocumentHeaderMetadataDto();
        return new DocumentHeaderMetadataDto(first.SupplierTrn, first.InvoiceNumber, first.Currency ?? shipment.Currency, first.TotalValue ?? shipment.TotalInvoiceValue, first.Incoterms ?? shipment.Incoterms);
    }

    private static int ElapsedMilliseconds(long started)
        => (int)Math.Min(int.MaxValue, Stopwatch.GetElapsedTime(started).TotalMilliseconds);
}
