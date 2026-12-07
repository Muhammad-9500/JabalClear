using System.Diagnostics;
using System.Net.Mail;
using System.Text.Json;
using System.Text.Json.Serialization;
using JabalClear.Data.EF;
using JabalClear.Data.Entities;
using JabalClear.Data.Enums;
using JabalClear.Services.EmailService;
using JabalClear.Services.Services.Interfaces;
using JabalClear.Shared.Dtos;
using JabalClear.Shared.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace JabalClear.Services.Services;

public sealed class SupplierRemediationAgent : TradeAgent, ISupplierRemediationAgent
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNameCaseInsensitive = true,
        Converters = { new JsonStringEnumConverter() }
    };

    private readonly AppDbContext _db;
    private readonly IEmailService _emailService;
    private readonly IAiRuntimeService _aiRuntime;
    private readonly ILogger<SupplierRemediationAgent> _logger;

    public SupplierRemediationAgent(
        AppDbContext db,
        IEmailService emailService,
        IAiRuntimeService aiRuntime,
        ILogger<SupplierRemediationAgent> logger)
    {
        _db = db;
        _emailService = emailService;
        _aiRuntime = aiRuntime;
        _logger = logger;
    }

    public override string Name => "SupplierRemediationAgent";

    public async Task<SupplierNoticeDraftDto?> DraftAsync(
        ComplianceAuditReportDto report,
        CancellationToken cancellationToken = default)
    {
        var started = Stopwatch.GetTimestamp();
        var shipment = await _db.Shipments
            .Include(x => x.Documents)
            .SingleOrDefaultAsync(x => x.Id == report.ShipmentId, cancellationToken)
            ?? throw new InvalidOperationException($"Shipment '{report.ShipmentId}' was not found before remediation drafting.");

        if (report.OverallSeverity == SeverityRating.Clear && report.Findings.Count == 0)
            return null;

        var itemIds = report.Findings
            .Where(x => x.ItemId.HasValue)
            .Select(x => x.ItemId!.Value)
            .Concat(report.Classifications.Select(x => x.ItemId))
            .Distinct()
            .ToArray();
        var items = await _db.ReconciledItems
            .AsNoTracking()
            .Where(x => itemIds.Contains(x.Id))
            .ToDictionaryAsync(x => x.Id, cancellationToken);

        var supplierEmail = report.SupplierEmail ?? FindDocumentContact(shipment.Documents, "supplier_email", "email");
        var supplierName = report.SupplierName ?? FindDocumentContact(shipment.Documents, "supplier_name", "name") ?? "Dubai Supplier";
        var recipient = string.IsNullOrWhiteSpace(supplierEmail) ? supplierName : supplierEmail;
        var subject = $"Pre-Shipment Compliance Corrections Required — Shipment {report.ShipmentId:N}";
        var englishBody = BuildEnglishNotice(report, items, supplierName, shipment);
        var arabicBody = BuildArabicNotice(report, items, supplierName, shipment);
        var combinedBody = $"{englishBody}\n\n----------------------------------------\n\n{arabicBody}";

        var action = new RemediationAction
        {
            ShipmentId = report.ShipmentId,
            Channel = RemediationChannel.Email,
            Recipient = recipient,
            DraftSubject = subject,
            DraftBody = combinedBody,
            ApprovalStatus = ApprovalStatus.Pending
        };
        _db.RemediationActions.Add(action);
        shipment.Status = ShipmentStatus.AwaitingApproval;
        await _db.SaveChangesAsync(cancellationToken);

        var draft = new SupplierNoticeDraftDto(
            report.ShipmentId,
            RemediationChannel.Email,
            recipient,
            subject,
            combinedBody,
            ApprovalStatus.Pending,
            englishBody,
            arabicBody,
            action.Id);

        await WriteDraftLogAsync(report, draft, action.Id, started, cancellationToken);
        return draft;
    }

    public async Task<ServiceResult> ApproveAndDispatchAsync(
        Guid remediationId,
        string approvedBy,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(approvedBy))
            return ServiceResult.Fail("The approving user is required.");

        var action = await _db.RemediationActions
            .Include(x => x.Shipment)
            .SingleOrDefaultAsync(x => x.Id == remediationId, cancellationToken);
        if (action is null)
            return ServiceResult.Fail("The remediation action was not found.");
        if (action.ApprovalStatus != ApprovalStatus.Pending)
            return ServiceResult.Fail($"The remediation action is already {action.ApprovalStatus}.");

        if (!_aiRuntime.IsMockFallback)
        {
            if (!IsValidEmail(action.Recipient))
                return ServiceResult.Fail("A valid supplier email is required before dispatch.");

            try
            {
                await _emailService.SendEmailAsync(action.Recipient, action.DraftSubject, action.DraftBody);
            }
            catch (Exception exception)
            {
                _logger.LogError(exception, "Supplier remediation email dispatch failed for {RemediationId}.", remediationId);
                return ServiceResult.Fail("The supplier notice could not be dispatched. The action remains pending.");
            }
        }

        action.ApprovalStatus = ApprovalStatus.Approved;
        action.ApprovedBy = int.TryParse(approvedBy, out var approverId) ? approverId : null;
        action.SentAt = DateTime.UtcNow;
        action.ApprovalStatus = ApprovalStatus.Sent;
        action.Shipment.Status = ShipmentStatus.Completed;

        _db.AgentExecutionLogs.Add(new AgentExecutionLog
        {
            ShipmentId = action.ShipmentId,
            AgentName = Name,
            StepAction = _aiRuntime.IsMockFallback ? "mock_supplier_notice_dispatched" : "supplier_notice_dispatched",
            InputPayload = JsonDocument.Parse(JsonSerializer.Serialize(new { remediation_id = remediationId, approved_by = approvedBy }, JsonOptions)),
            OutputPayload = JsonDocument.Parse(JsonSerializer.Serialize(new { status = ApprovalStatus.Sent.ToString(), sent_at = action.SentAt }, JsonOptions)),
            CreatedAt = DateTime.UtcNow
        });
        await _db.SaveChangesAsync(cancellationToken);
        return ServiceResult.Ok(_aiRuntime.IsMockFallback ? "Supplier notice dispatch recorded in MockFallback mode." : "Supplier notice dispatched successfully.");
    }

    private async Task WriteDraftLogAsync(ComplianceAuditReportDto report, SupplierNoticeDraftDto draft, Guid remediationId, long started, CancellationToken cancellationToken)
    {
        _db.AgentExecutionLogs.Add(new AgentExecutionLog
        {
            ShipmentId = report.ShipmentId,
            AgentName = Name,
            StepAction = "supplier_notice_drafted",
            InputPayload = JsonDocument.Parse(JsonSerializer.Serialize(new { report.ShipmentId, remediation_id = remediationId }, JsonOptions)),
            OutputPayload = JsonDocument.Parse(JsonSerializer.Serialize(draft, JsonOptions)),
            ExecutionMs = ElapsedMilliseconds(started),
            CreatedAt = DateTime.UtcNow
        });
        await _db.SaveChangesAsync(cancellationToken);
    }

    private static string BuildEnglishNotice(
        ComplianceAuditReportDto report,
        IReadOnlyDictionary<Guid, ReconciledItem> items,
        string supplierName,
        Shipment shipment)
    {
        var lines = new List<string>
        {
            $"Dear {supplierName},",
            string.Empty,
            "Our pre-shipment compliance review for the Dubai-to-Nigeria shipment identified corrections required before dispatch.",
            $"Shipment: {report.ShipmentId}",
            $"Route: {shipment.OriginHub} to {shipment.DestinationPort}, {shipment.DestinationCountry}",
            string.Empty,
            "Required invoice and document corrections:"
        };

        foreach (var finding in report.Findings)
        {
            var description = finding.ItemId.HasValue && items.TryGetValue(finding.ItemId.Value, out var item)
                ? item.RawDescription
                : "Shipment-level requirement";
            lines.Add($"- [{finding.Severity.ToString().ToUpperInvariant()}] {description}: {finding.Message}");
        }

        foreach (var classification in report.Classifications)
        {
            var description = items.TryGetValue(classification.ItemId, out var item) ? item.RawDescription : "Line item";
            lines.Add($"- Confirm '{description}' is declared with GCC HS {classification.GccHsCode} and Nigerian CET HS {classification.DestinationCetHsCode}.");
        }

        lines.AddRange([
            string.Empty,
            $"Please provide the missing certificates and corrected documents. Current estimated Nigerian duty is NGN {report.TotalDutyNgn:N2}; estimated VAT is NGN {report.TotalVatNgn:N2}.",
            "Please confirm the corrections and return the revised commercial invoice, packing list, and certificates before shipment release.",
            string.Empty,
            "Regards,",
            "JabalClear Trade Compliance"
        ]);
        return string.Join(Environment.NewLine, lines);
    }

    private static string BuildArabicNotice(
        ComplianceAuditReportDto report,
        IReadOnlyDictionary<Guid, ReconciledItem> items,
        string supplierName,
        Shipment shipment)
    {
        var lines = new List<string>
        {
            $"السادة/ {supplierName} المحترمين،",
            string.Empty,
            "بعد مراجعة مستندات الشحنة من دبي إلى نيجيريا، تم تحديد تصحيحات مطلوبة قبل الإرسال.",
            $"رقم الشحنة: {report.ShipmentId}",
            $"المسار: {shipment.OriginHub} إلى {shipment.DestinationPort}، {shipment.DestinationCountry}",
            string.Empty,
            "التصحيحات والمستندات المطلوبة:"
        };

        foreach (var finding in report.Findings)
        {
            var description = finding.ItemId.HasValue && items.TryGetValue(finding.ItemId.Value, out var item)
                ? item.RawDescription
                : "متطلب عام للشحنة";
            lines.Add($"- [{finding.Severity.ToString().ToUpperInvariant()}] {description}: {TranslateFinding(finding.Message)}");
        }

        lines.AddRange([
            string.Empty,
            "يرجى تزويدنا بشهادة SONCAP وأي شهادات أو تصاريح ناقصة، وإرسال الفاتورة التجارية وقائمة التعبئة المصححتين.",
            "لا يمكن الإفراج عن الشحنة قبل مراجعة التصحيحات والموافقة عليها.",
            string.Empty,
            "مع التحية،",
            "فريق الامتثال التجاري في JabalClear"
        ]);
        return string.Join(Environment.NewLine, lines);
    }

    private static string TranslateFinding(string message)
        => message.Contains("SONCAP", StringComparison.OrdinalIgnoreCase)
            ? "يرجى تقديم شهادة SONCAP للمنتج."
            : message.Contains("Form M", StringComparison.OrdinalIgnoreCase)
                ? "يرجى تقديم أو استكمال متطلبات نموذج Form M."
                : message.Contains("mismatch", StringComparison.OrdinalIgnoreCase)
                    ? "يرجى تصحيح الكمية أو الوزن أو عدد الطرود ليتطابق مع قائمة التعبئة."
                    : "يرجى مراجعة هذا البند وتصحيح المستندات المطلوبة.";

    private static string? FindDocumentContact(IEnumerable<ShipmentDocument> documents, params string[] keys)
    {
        foreach (var document in documents)
        {
            foreach (var source in new[] { document.Metadata, document.RawOcrJson })
            {
                if (source is null || source.RootElement.ValueKind != JsonValueKind.Object)
                    continue;
                foreach (var key in keys)
                {
                    if (source.RootElement.TryGetProperty(key, out var property) && property.ValueKind == JsonValueKind.String)
                        return property.GetString();
                }
            }
        }
        return null;
    }

    private static bool IsValidEmail(string value)
        => MailAddress.TryCreate(value, out var address) && address.Address.Contains('@');

    private static int ElapsedMilliseconds(long started)
        => (int)Math.Min(int.MaxValue, Stopwatch.GetElapsedTime(started).TotalMilliseconds);
}
