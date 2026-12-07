using System.Diagnostics;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Text.RegularExpressions;
using JabalClear.Data.EF;
using JabalClear.Data.Entities;
using JabalClear.Data.Enums;
using JabalClear.Data.Repositories;
using JabalClear.Services.Services.Interfaces;
using JabalClear.Shared.Dtos;
using JabalClear.Shared.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace JabalClear.Services.Services;

public sealed class DualTariffComplianceAgent : TradeAgent, IDualTariffComplianceAgent
{
    private static readonly Regex NonWordRegex = new("[^a-z0-9]+", RegexOptions.Compiled | RegexOptions.IgnoreCase);
    private static readonly HashSet<string> GenericWords = new(StringComparer.OrdinalIgnoreCase)
    {
        "item", "items", "assorted", "mixed", "accessories", "accessory", "goods", "parts", "set", "sets", "kit", "kits"
    };
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNameCaseInsensitive = true,
        Converters = { new JsonStringEnumConverter() }
    };

    private readonly AppDbContext _db;
    private readonly ITariffRepository _tariffRepository;
    private readonly IAiRuntimeService _aiRuntime;
    private readonly AiSettings _settings;
    private readonly ILogger<DualTariffComplianceAgent> _logger;

    public DualTariffComplianceAgent(
        AppDbContext db,
        ITariffRepository tariffRepository,
        IAiRuntimeService aiRuntime,
        IOptions<AiSettings> settings,
        ILogger<DualTariffComplianceAgent> logger)
    {
        _db = db;
        _tariffRepository = tariffRepository;
        _aiRuntime = aiRuntime;
        _settings = settings.Value;
        _logger = logger;
    }

    public override string Name => "DualTariffComplianceAgent";

    public async Task<ComplianceAuditReportDto> AuditAsync(
        ReconciledManifestDto manifest,
        CancellationToken cancellationToken = default)
    {
        var started = Stopwatch.GetTimestamp();

        try
        {
            var shipment = await _db.Shipments
                .AsNoTracking()
                .Include(x => x.Documents)
                .SingleOrDefaultAsync(x => x.Id == manifest.ShipmentId, cancellationToken)
                ?? throw new InvalidOperationException($"Shipment '{manifest.ShipmentId}' was not found before tariff compliance auditing.");

            var classifications = new List<ComplianceClassificationDto>();
            var findings = new List<ComplianceFindingDto>();
            var ruleResults = new List<RegulatoryRuleResultDto>();
            var itemValues = ResolveItemValues(manifest.Items, shipment.TotalInvoiceValue);

            foreach (var item in manifest.Items)
            {
                cancellationToken.ThrowIfCancellationRequested();
                var tariffResult = await FindAuthoritativeTariffAsync(item, cancellationToken);
                var itemValueAed = ToAed(itemValues[item.ItemId], shipment.Currency);
                var itemValueNgn = itemValueAed * PositiveFxRate;

                if (tariffResult is null)
                {
                    findings.Add(new ComplianceFindingDto(
                        item.ItemId,
                        SeverityRating.Critical,
                        "TARIFF_CLASSIFICATION_UNRESOLVED",
                        $"No sufficiently reliable seeded tariff match was found for '{item.RawDescription}'. No HS code was invented.",
                        "JabalClear tariff authority: classification requires an authoritative seeded match.",
                        Array.Empty<string>()));
                    continue;
                }

                var rules = ReadRules(tariffResult.Tariff);
                var nigeriaDutyRate = rules.NigeriaDutyRatePct ?? tariffResult.Tariff.DutyRatePct;
                var gccDutyAed = RoundMoney(itemValueAed * tariffResult.Tariff.DutyRatePct / 100m);
                var nigeriaDutyNgn = RoundMoney(itemValueNgn * nigeriaDutyRate / 100m);
                var vatNgn = RoundMoney((itemValueNgn + nigeriaDutyNgn) * _settings.NigeriaVatRatePct / 100m);
                var vatAed = RoundMoney(vatNgn / PositiveFxRate);
                var permits = rules.RequiredPermits;
                var legalCitation = BuildLegalCitation(tariffResult.Tariff, rules);

                classifications.Add(new ComplianceClassificationDto(
                    item.ItemId,
                    tariffResult.Tariff.HsCode,
                    rules.NigeriaCetHsCode ?? string.Empty,
                    decimal.Round((decimal)Math.Clamp(tariffResult.Score, 0d, 1d), 4),
                    nigeriaDutyRate,
                    gccDutyAed,
                    nigeriaDutyNgn,
                    _settings.NigeriaVatRatePct,
                    vatAed,
                    vatNgn,
                    permits,
                    legalCitation,
                    tariffResult.Tariff.DutyRatePct,
                    nigeriaDutyRate));

                AddItemRegulatoryFindings(
                    item,
                    shipment.Documents,
                    rules,
                    ruleResults,
                    findings,
                    permits,
                    legalCitation);

                if (item.DiscrepancyFlag)
                {
                    findings.Add(new ComplianceFindingDto(
                        item.ItemId,
                        SeverityRating.Warning,
                        "DOCUMENT_RECONCILIATION_DISCREPANCY",
                        item.DiscrepancyReason ?? "Invoice and packing-list values require review.",
                        "JabalClear VisionReconciliationAgent reconciliation result.",
                        permits));
                }
            }

            var report = new ComplianceAuditReportDto(
                manifest.ShipmentId,
                HighestSeverity(findings),
                findings.Any(x => x.Severity != SeverityRating.Clear),
                classifications,
                findings,
                PositiveFxRate,
                RoundMoney(classifications.Sum(x => x.EstimatedDutyAed)),
                RoundMoney(classifications.Sum(x => x.EstimatedDutyLocal)),
                RoundMoney(classifications.Sum(x => x.EstimatedVatAed)),
                RoundMoney(classifications.Sum(x => x.EstimatedVatLocal)),
                ruleResults,
                FindDocumentContact(shipment.Documents, "supplier_name", "name"),
                FindDocumentContact(shipment.Documents, "supplier_email", "email"),
                FindDocumentContact(shipment.Documents, "supplier_phone", "phone"));

            await PersistClassificationsAsync(manifest, classifications, cancellationToken);
            await WriteExecutionLogAsync(manifest, report, started, cancellationToken);
            return report;
        }
        catch (Exception exception)
        {
            _logger.LogError(exception, "Dual tariff compliance audit failed for shipment {ShipmentId}.", manifest.ShipmentId);
            await WriteFailureLogAsync(manifest, exception, started);
            throw;
        }
    }

    private async Task<TariffSearchResult?> FindAuthoritativeTariffAsync(ReconciledItemDto item, CancellationToken cancellationToken)
    {
        var candidates = await _tariffRepository.SearchAsync(
            item.NormalizedDescription,
            queryEmbedding: BuildEmbedding(item.RawDescription),
            maxResults: Math.Max(1, _settings.MaxTariffCandidates),
            cancellationToken);

        return candidates
            .Select(candidate => new { Candidate = candidate, Match = StrictMatchScore(item.RawDescription, candidate.Tariff.Description) })
            .Where(x => x.Match >= 0.35d && HasAtLeastTwoMeaningfulSharedTokens(item.RawDescription, x.Candidate.Tariff.Description))
            .OrderByDescending(x => x.Match)
            .ThenByDescending(x => x.Candidate.Score)
            .Select(x => new TariffSearchResult(x.Candidate.Tariff, x.Match))
            .FirstOrDefault();
    }

    private void AddItemRegulatoryFindings(
        ReconciledItemDto item,
        IEnumerable<ShipmentDocument> documents,
        TariffRules rules,
        ICollection<RegulatoryRuleResultDto> ruleResults,
        ICollection<ComplianceFindingDto> findings,
        IReadOnlyList<string> permits,
        string legalCitation)
    {
        AddRule("FORM_M", rules.FormMRequired, HasEvidence(documents, "FORM_M", "FORM M"), SeverityRating.Warning,
            "Nigeria Form M is required before import documentation can be finalized.",
            "Nigeria Customs Service Form M import documentation requirements.");

        AddRule("SONCAP", rules.SoncapRequired, HasEvidence(documents, "SONCAP"), SeverityRating.Critical,
            "SONCAP Product Certificate evidence was not found for this regulated product.",
            "Standards Organisation of Nigeria Conformity Assessment Programme (SONCAP).");

        AddRule("NAFDAC", rules.NafdacRequired, HasEvidence(documents, "NAFDAC"), SeverityRating.Critical,
            "NAFDAC import approval evidence was not found for this regulated product.",
            "NAFDAC import permit and regulated-product requirements.");

        var reExportRequired = IsDubaiReExportRestricted(item.RawDescription);
        AddRule("DUBAI_RE_EXPORT", reExportRequired, HasEvidence(documents, "DUBAI_REEXPORT", "DUBAI RE-EXPORT", "RE_EXPORT_AUTHORIZATION"), SeverityRating.Warning,
            "Dubai re-export authorization or supporting declaration is required for this controlled category.",
            "Dubai Customs re-export and restricted-goods declaration requirements.");

        void AddRule(string ruleName, bool required, bool satisfied, SeverityRating severity, string message, string citation)
        {
            if (!required)
                return;

            var resultSeverity = satisfied ? SeverityRating.Clear : severity;
            var resultMessage = satisfied ? $"{ruleName} evidence was identified." : message;
            ruleResults.Add(new RegulatoryRuleResultDto(ruleName, true, satisfied, resultSeverity, resultMessage, citation));
            if (!satisfied)
            {
                findings.Add(new ComplianceFindingDto(item.ItemId, severity, ruleName, message, citation, permits));
            }
        }
    }

    private async Task PersistClassificationsAsync(
        ReconciledManifestDto manifest,
        IReadOnlyList<ComplianceClassificationDto> classifications,
        CancellationToken cancellationToken)
    {
        var itemIds = manifest.Items.Select(x => x.ItemId).ToArray();
        var items = await _db.ReconciledItems
            .Where(x => itemIds.Contains(x.Id))
            .Include(x => x.TariffClassifications)
            .ToListAsync(cancellationToken);

        foreach (var item in items)
            _db.TariffClassifications.RemoveRange(item.TariffClassifications);

        foreach (var classification in classifications)
        {
            var item = items.FirstOrDefault(x => x.Id == classification.ItemId);
            if (item is null)
                continue;

            _db.TariffClassifications.Add(new TariffClassification
            {
                ReconciledItemId = item.Id,
                GccHsCode = classification.GccHsCode,
                DestinationCetHsCode = classification.DestinationCetHsCode,
                ConfidenceScore = classification.ConfidenceScore,
                DutyRatePct = classification.NigeriaDutyRatePct == 0 ? classification.DutyRatePct : classification.NigeriaDutyRatePct,
                EstimatedDutyAed = classification.EstimatedDutyAed,
                EstimatedDutyLocal = classification.EstimatedDutyLocal,
                RequiredPermits = JsonDocument.Parse(JsonSerializer.Serialize(classification.RequiredPermits ?? Array.Empty<string>(), JsonOptions)),
                LegalCitation = classification.LegalCitation
            });
        }

        await _db.SaveChangesAsync(cancellationToken);
    }

    private async Task WriteExecutionLogAsync(ReconciledManifestDto manifest, ComplianceAuditReportDto report, long started, CancellationToken cancellationToken)
    {
        _db.AgentExecutionLogs.Add(new AgentExecutionLog
        {
            ShipmentId = manifest.ShipmentId,
            AgentName = Name,
            StepAction = _aiRuntime.IsMockFallback ? "mock_dual_tariff_compliance" : "dual_tariff_compliance",
            InputPayload = JsonDocument.Parse(JsonSerializer.Serialize(manifest, JsonOptions)),
            OutputPayload = JsonDocument.Parse(JsonSerializer.Serialize(report, JsonOptions)),
            ExecutionMs = ElapsedMilliseconds(started),
            CreatedAt = DateTime.UtcNow
        });
        await _db.SaveChangesAsync(cancellationToken);
    }

    private async Task WriteFailureLogAsync(ReconciledManifestDto manifest, Exception exception, long started)
    {
        try
        {
            _db.AgentExecutionLogs.Add(new AgentExecutionLog
            {
                ShipmentId = manifest.ShipmentId,
                AgentName = Name,
                StepAction = "dual_tariff_compliance_failed",
                OutputPayload = JsonDocument.Parse(JsonSerializer.Serialize(new { error = exception.Message }, JsonOptions)),
                ExecutionMs = ElapsedMilliseconds(started),
                CreatedAt = DateTime.UtcNow
            });
            await _db.SaveChangesAsync(CancellationToken.None);
        }
        catch (Exception logException)
        {
            _logger.LogWarning(logException, "Unable to write the compliance failure log.");
        }
    }

    private decimal PositiveFxRate => _settings.FxRateAedToNgn > 0 ? _settings.FxRateAedToNgn : 1m;

    private static Dictionary<Guid, decimal> ResolveItemValues(IReadOnlyList<ReconciledItemDto> items, decimal shipmentTotal)
    {
        var explicitTotal = items.Sum(x => x.FobValue ?? 0m);
        var remaining = Math.Max(0m, shipmentTotal - explicitTotal);
        var quantityTotal = items.Sum(x => x.FobValue.HasValue ? 0m : Math.Max(0m, x.Quantity));
        return items.ToDictionary(
            x => x.ItemId,
            x => x.FobValue ?? (quantityTotal > 0 ? remaining * Math.Max(0m, x.Quantity) / quantityTotal : 0m));
    }

    private decimal ToAed(decimal value, string currency)
        => currency.Equals("NGN", StringComparison.OrdinalIgnoreCase) ? value / PositiveFxRate : value;

    private static TariffRules ReadRules(TariffKnowledgeBase tariff)
    {
        if (tariff.PermitRules is null)
            return new TariffRules(null, null, true, false, false, ["FORM_M"]);

        var root = tariff.PermitRules.RootElement;
        return new TariffRules(
            GetString(root, "nigeria_cet_hs_code"),
            GetDecimal(root, "nigeria_duty_rate_pct"),
            GetBoolean(root, "form_m_required", true),
            GetBoolean(root, "soncap_required"),
            GetBoolean(root, "nafdac_required"),
            GetStringArray(root, "required_permits"));
    }

    private static string BuildLegalCitation(TariffKnowledgeBase tariff, TariffRules rules)
        => $"GCC HS {tariff.HsCode} duty authority; Nigeria CET HS {rules.NigeriaCetHsCode ?? "unavailable"}; permit rules sourced from seeded JabalClear tariff knowledge base.";

    private static bool HasEvidence(IEnumerable<ShipmentDocument> documents, params string[] terms)
        => documents.Any(document =>
        {
            var searchable = string.Join(' ',
                document.FileUrl,
                document.Metadata?.RootElement.ToString() ?? string.Empty,
                document.RawOcrJson?.RootElement.ToString() ?? string.Empty);
            return terms.Any(term => searchable.Contains(term, StringComparison.OrdinalIgnoreCase));
        });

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

    private static bool IsDubaiReExportRestricted(string description)
        => description.Contains("lithium", StringComparison.OrdinalIgnoreCase) ||
           description.Contains("battery", StringComparison.OrdinalIgnoreCase) ||
           description.Contains("power bank", StringComparison.OrdinalIgnoreCase);

    private static SeverityRating HighestSeverity(IEnumerable<ComplianceFindingDto> findings)
        => findings.Select(x => x.Severity).DefaultIfEmpty(SeverityRating.Clear).Max();

    private static double StrictMatchScore(string left, string right)
    {
        var leftTokens = MeaningfulTokens(left);
        var rightTokens = MeaningfulTokens(right);
        var union = leftTokens.Union(rightTokens, StringComparer.OrdinalIgnoreCase).Count();
        var intersection = leftTokens.Intersect(rightTokens, StringComparer.OrdinalIgnoreCase).Count();
        if (union == 0)
            return 0;

        var leftNormalized = Normalize(left);
        var rightNormalized = Normalize(right);
        if (leftNormalized.Equals(rightNormalized, StringComparison.OrdinalIgnoreCase) ||
            leftNormalized.Contains(rightNormalized, StringComparison.OrdinalIgnoreCase) ||
            rightNormalized.Contains(leftNormalized, StringComparison.OrdinalIgnoreCase))
            return 1;

        return (double)intersection / union;
    }

    private static bool HasAtLeastTwoMeaningfulSharedTokens(string left, string right)
        => MeaningfulTokens(left).Intersect(MeaningfulTokens(right), StringComparer.OrdinalIgnoreCase).Count() >= 2;

    private static HashSet<string> MeaningfulTokens(string value)
        => Normalize(value).Split(' ', StringSplitOptions.RemoveEmptyEntries)
            .Where(x => x.Length > 2 && !GenericWords.Contains(x))
            .ToHashSet(StringComparer.OrdinalIgnoreCase);

    private static string Normalize(string value)
        => NonWordRegex.Replace(value.ToLowerInvariant(), " ").Trim();

    private static string? GetString(JsonElement root, string property)
        => root.TryGetProperty(property, out var value) && value.ValueKind == JsonValueKind.String ? value.GetString() : null;

    private static decimal? GetDecimal(JsonElement root, string property)
        => root.TryGetProperty(property, out var value) && value.TryGetDecimal(out var result) ? result : null;

    private static bool GetBoolean(JsonElement root, string property, bool defaultValue = false)
        => root.TryGetProperty(property, out var value) && value.ValueKind is JsonValueKind.True or JsonValueKind.False ? value.GetBoolean() : defaultValue;

    private static IReadOnlyList<string> GetStringArray(JsonElement root, string property)
        => root.TryGetProperty(property, out var value) && value.ValueKind == JsonValueKind.Array
            ? value.EnumerateArray().Where(x => x.ValueKind == JsonValueKind.String).Select(x => x.GetString()!).ToArray()
            : Array.Empty<string>();

    private static decimal RoundMoney(decimal value) => decimal.Round(value, 2, MidpointRounding.AwayFromZero);

    private static double[] BuildEmbedding(string value)
    {
        const int dimensions = 32;
        var vector = new double[dimensions];
        foreach (var token in NonWordRegex.Split(value.ToLowerInvariant()).Where(x => x.Length > 2))
        {
            var hash = 2166136261u;
            foreach (var character in token)
            {
                hash ^= character;
                hash *= 16777619u;
            }

            vector[hash % dimensions] += 1d;
        }

        var magnitude = Math.Sqrt(vector.Sum(x => x * x));
        if (magnitude > 0)
        {
            for (var index = 0; index < vector.Length; index++)
                vector[index] /= magnitude;
        }

        return vector;
    }

    private static int ElapsedMilliseconds(long started)
        => (int)Math.Min(int.MaxValue, Stopwatch.GetElapsedTime(started).TotalMilliseconds);

    private sealed record TariffRules(
        string? NigeriaCetHsCode,
        decimal? NigeriaDutyRatePct,
        bool FormMRequired,
        bool SoncapRequired,
        bool NafdacRequired,
        IReadOnlyList<string> RequiredPermits);
}
