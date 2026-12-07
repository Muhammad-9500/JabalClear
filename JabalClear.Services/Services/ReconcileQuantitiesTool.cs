using System.Text.RegularExpressions;
using JabalClear.Services.Services.Interfaces;
using JabalClear.Shared.Dtos;

namespace JabalClear.Services.Services;

public sealed class ReconcileQuantitiesTool : IReconcileQuantitiesTool
{
    private static readonly HashSet<string> GenericWords = new(StringComparer.OrdinalIgnoreCase)
    {
        "item", "items", "assorted", "mixed", "accessories", "accessory", "goods", "parts", "set", "sets", "kit", "kits"
    };

    private static readonly Regex NonWordRegex = new("[^a-z0-9]+", RegexOptions.Compiled | RegexOptions.IgnoreCase);

    public IReadOnlyList<ReconciledItemDto> Reconcile(
        IReadOnlyList<ParsedDocumentLineDto> invoiceLines,
        IReadOnlyList<ParsedDocumentLineDto> packingLines)
    {
        var remainingPacking = packingLines.ToList();
        var result = new List<ReconciledItemDto>();

        foreach (var invoiceLine in invoiceLines)
        {
            var matchIndex = FindStrictMatch(invoiceLine, remainingPacking);
            var packingLine = matchIndex >= 0 ? remainingPacking[matchIndex] : null;
            if (matchIndex >= 0)
                remainingPacking.RemoveAt(matchIndex);

            var reasons = new List<string>();
            if (packingLine is null)
            {
                reasons.Add("No sufficiently similar packing-list line found; automatic matching was rejected.");
            }
            else
            {
                if (invoiceLine.Quantity != packingLine.Quantity)
                    reasons.Add($"Quantity mismatch: invoice {invoiceLine.Quantity} vs packing list {packingLine.Quantity}.");
                if (invoiceLine.NetWeightKg.HasValue && packingLine.NetWeightKg.HasValue && invoiceLine.NetWeightKg != packingLine.NetWeightKg)
                    reasons.Add($"Net-weight mismatch: invoice {invoiceLine.NetWeightKg} kg vs packing list {packingLine.NetWeightKg} kg.");
                if (invoiceLine.GrossWeightKg.HasValue && packingLine.GrossWeightKg.HasValue && invoiceLine.GrossWeightKg != packingLine.GrossWeightKg)
                    reasons.Add($"Gross-weight mismatch: invoice {invoiceLine.GrossWeightKg} kg vs packing list {packingLine.GrossWeightKg} kg.");
                if (invoiceLine.Cartons.HasValue && packingLine.Cartons.HasValue && invoiceLine.Cartons != packingLine.Cartons)
                    reasons.Add($"Carton mismatch: invoice {invoiceLine.Cartons} vs packing list {packingLine.Cartons}.");
            }

            var totalWeight = invoiceLine.NetWeightKg ?? invoiceLine.GrossWeightKg;
            result.Add(new ReconciledItemDto(
                Guid.NewGuid(),
                invoiceLine.Description,
                Normalize(invoiceLine.Description),
                invoiceLine.Quantity,
                invoiceLine.Quantity > 0 && totalWeight.HasValue ? decimal.Round(totalWeight.Value / invoiceLine.Quantity, 3) : null,
                totalWeight,
                invoiceLine.Value,
                reasons.Count > 0,
                reasons.Count > 0 ? string.Join(" ", reasons) : null));
        }

        foreach (var unmatched in remainingPacking)
        {
            result.Add(new ReconciledItemDto(
                Guid.NewGuid(),
                unmatched.Description,
                Normalize(unmatched.Description),
                unmatched.Quantity,
                null,
                unmatched.NetWeightKg ?? unmatched.GrossWeightKg,
                null,
                true,
                "Packing-list line has no sufficiently similar commercial-invoice line."));
        }

        return result;
    }

    private static int FindStrictMatch(ParsedDocumentLineDto invoiceLine, IReadOnlyList<ParsedDocumentLineDto> candidates)
    {
        var invoiceTokens = MeaningfulTokens(invoiceLine.Description);
        if (invoiceTokens.Count == 0)
            return -1;

        var bestIndex = -1;
        var bestScore = 0d;
        for (var index = 0; index < candidates.Count; index++)
        {
            var candidateTokens = MeaningfulTokens(candidates[index].Description);
            var intersection = invoiceTokens.Intersect(candidateTokens, StringComparer.OrdinalIgnoreCase).Count();
            var union = invoiceTokens.Union(candidateTokens, StringComparer.OrdinalIgnoreCase).Count();
            var jaccard = union == 0 ? 0d : (double)intersection / union;
            var exactOrContains = Normalize(invoiceLine.Description).Equals(Normalize(candidates[index].Description), StringComparison.OrdinalIgnoreCase) ||
                Normalize(invoiceLine.Description).Contains(Normalize(candidates[index].Description), StringComparison.OrdinalIgnoreCase) ||
                Normalize(candidates[index].Description).Contains(Normalize(invoiceLine.Description), StringComparison.OrdinalIgnoreCase);

            var accepted = exactOrContains || (intersection >= 2 && jaccard >= 0.45d);
            var score = exactOrContains ? 1d : jaccard;
            if (accepted && score > bestScore)
            {
                bestScore = score;
                bestIndex = index;
            }
        }

        return bestIndex;
    }

    private static HashSet<string> MeaningfulTokens(string value)
        => Normalize(value).Split(' ', StringSplitOptions.RemoveEmptyEntries)
            .Where(x => x.Length > 2 && !GenericWords.Contains(x))
            .ToHashSet(StringComparer.OrdinalIgnoreCase);

    private static string Normalize(string value)
        => NonWordRegex.Replace(value.ToLowerInvariant(), " ").Trim();
}
