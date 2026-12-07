using JabalClear.Services.Services.Interfaces;
using JabalClear.Shared.Dtos;

namespace JabalClear.Services.Services;

public sealed class SplitBundledItemsTool : ISplitBundledItemsTool
{
    public IReadOnlyList<ParsedDocumentLineDto> Split(IReadOnlyList<ParsedDocumentLineDto> lines)
        => lines.SelectMany(SplitLine).ToArray();

    private static IEnumerable<ParsedDocumentLineDto> SplitLine(ParsedDocumentLineDto line)
    {
        var description = line.Description.ToLowerInvariant();
        var parts = GetBundleParts(description);
        if (parts is null)
            return [line];

        var remainingQuantity = line.Quantity;
        var remainingNet = line.NetWeightKg;
        var remainingGross = line.GrossWeightKg;
        var remainingValue = line.Value;
        var remainingCartons = line.Cartons;
        var result = new List<ParsedDocumentLineDto>();

        for (var index = 0; index < parts.Length; index++)
        {
            var isLast = index == parts.Length - 1;
            var quantity = isLast ? remainingQuantity : decimal.Round(line.Quantity * parts[index].Ratio, 3);
            var net = SplitValue(remainingNet, line.NetWeightKg, parts[index].Ratio, isLast);
            var gross = SplitValue(remainingGross, line.GrossWeightKg, parts[index].Ratio, isLast);
            var value = SplitValue(remainingValue, line.Value, parts[index].Ratio, isLast);
            var cartons = SplitValue(remainingCartons, line.Cartons, parts[index].Ratio, isLast);

            result.Add(new ParsedDocumentLineDto(parts[index].Description, quantity, net, gross, value, cartons));
            remainingQuantity -= quantity;
            remainingNet = Subtract(remainingNet, net);
            remainingGross = Subtract(remainingGross, gross);
            remainingValue = Subtract(remainingValue, value);
            remainingCartons = Subtract(remainingCartons, cartons);
        }

        return result;
    }

    private static BundlePart[]? GetBundleParts(string description)
    {
        var phone = description.Contains("phone") || description.Contains("mobile") || description.Contains("smartphone");
        var solar = description.Contains("solar") || description.Contains("pv") || description.Contains("photovoltaic");
        var assorted = description.Contains("assorted") || description.Contains("mixed") || description.Contains("bundle") || description.Contains("kit");

        if (!assorted && !(phone && solar))
            return null;

        if (phone && solar)
        {
            return
            [
                new("USB-C charging and data cables", 0.25m),
                new("USB-C wall chargers", 0.20m),
                new("Lithium-ion power banks", 0.20m),
                new("Protective phone cases", 0.15m),
                new("MC4 photovoltaic connector sets", 0.20m)
            ];
        }

        if (phone)
        {
            return
            [
                new("USB-C charging and data cables", 0.30m),
                new("USB-C wall chargers", 0.25m),
                new("Lithium-ion power banks", 0.20m),
                new("Protective phone cases", 0.25m)
            ];
        }

        if (solar)
        {
            return
            [
                new("Solar photovoltaic panels", 0.35m),
                new("Solar charge controllers", 0.20m),
                new("Solar inverters", 0.20m),
                new("Lithium-ion solar batteries", 0.25m)
            ];
        }

        return null;
    }

    private static decimal? SplitValue(decimal? remaining, decimal? original, decimal ratio, bool isLast)
        => remaining is null ? null : isLast ? remaining : decimal.Round(original!.Value * ratio, 3);

    private static decimal? Subtract(decimal? value, decimal? amount)
        => value is null || amount is null ? value : value.Value - amount.Value;

    private sealed record BundlePart(string Description, decimal Ratio);
}
