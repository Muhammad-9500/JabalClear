using System.Text.Json;
using System.Text.RegularExpressions;
using JabalClear.Data.Entities;
using JabalClear.Data.Enums;
using JabalClear.Data.EF;
using Microsoft.EntityFrameworkCore;

namespace JabalClear.Data.Seeding;

public static class TariffSeeder
{
    private static readonly Regex NonWordRegex = new("[^a-z0-9]+", RegexOptions.Compiled | RegexOptions.IgnoreCase);
    private sealed record TariffSeed(
        int Id,
        string Description,
        string GccHsCode,
        string NigeriaCetHsCode,
        decimal GccDutyRatePct,
        decimal NigeriaDutyRatePct,
        bool SoncapRequired,
        bool NafdacRequired);

    private static readonly TariffSeed[] Seeds =
    [
        new(1, "Solar inverter, 5kW hybrid", "8504.40.90", "8504.40.90", 5, 5, true, false),
        new(2, "Solar inverter, 10kW off-grid", "8504.40.90", "8504.40.90", 5, 5, true, false),
        new(3, "MPPT solar charge controller", "9032.89.00", "9032.89.00", 5, 5, true, false),
        new(4, "PWM solar charge controller", "9032.89.00", "9032.89.00", 5, 5, true, false),
        new(5, "Lead-acid solar storage battery", "8507.10.00", "8507.10.00", 5, 20, true, false),
        new(6, "Lithium-ion solar battery pack", "8507.60.00", "8507.60.00", 5, 20, true, false),
        new(7, "LiFePO4 energy-storage battery", "8507.60.00", "8507.60.00", 5, 20, true, false),
        new(8, "Monocrystalline solar photovoltaic panel", "8541.43.00", "8541.43.00", 0, 5, true, false),
        new(9, "Thin-film solar photovoltaic panel", "8541.43.00", "8541.43.00", 0, 5, true, false),
        new(10, "Integrated solar street light", "9405.41.00", "9405.41.00", 5, 20, true, false),
        new(11, "Solar water pump", "8413.70.90", "8413.70.90", 5, 5, true, false),
        new(12, "DC solar ventilation fan", "8414.59.00", "8414.59.00", 5, 20, true, false),
        new(13, "USB-C wall charger", "8504.40.90", "8504.40.90", 5, 20, true, false),
        new(14, "Multi-port USB charger", "8504.40.90", "8504.40.90", 5, 20, true, false),
        new(15, "Lithium-ion power bank", "8507.60.00", "8507.60.00", 5, 20, true, false),
        new(16, "Protective mobile-phone case", "3926.90.99", "3926.90.99", 5, 20, false, false),
        new(17, "USB-C charging and data cable", "8544.42.90", "8544.42.90", 5, 20, true, false),
        new(18, "HDMI and electronic data cable", "8544.42.90", "8544.42.90", 5, 20, true, false),
        new(19, "Bluetooth wireless earphones", "8518.30.00", "8518.30.00", 5, 20, true, false),
        new(20, "Tempered-glass mobile screen protector", "7007.19.00", "7007.19.00", 5, 20, false, false),
        new(21, "LED electric bulb", "8539.52.00", "8539.52.00", 5, 20, true, false),
        new(22, "LED solar floodlight", "9405.42.00", "9405.42.00", 5, 20, true, false),
        new(23, "Smart electricity and solar energy meter", "9028.30.00", "9028.30.00", 5, 5, true, false),
        new(24, "MC4 photovoltaic connector set", "8536.69.90", "8536.69.90", 5, 20, true, false),
        new(25, "Solar photovoltaic DC cable", "8544.60.90", "8544.60.90", 5, 20, true, false)
    ];

    public static async Task SeedAsync(AppDbContext db, CancellationToken cancellationToken = default)
    {
        var existingRows = await db.TariffKnowledgeBases.ToListAsync(cancellationToken);
        if (existingRows.Count > 0)
        {
            foreach (var row in existingRows.Where(x => x.Embedding is null))
                row.Embedding = BuildEmbedding(row.Description);

            if (existingRows.Any(x => x.Embedding is not null))
                await db.SaveChangesAsync(cancellationToken);
            return;
        }

        var rows = Seeds.Select(seed => new TariffKnowledgeBase
        {
            Id = seed.Id,
            Jurisdiction = JurisdictionType.Gcc,
            HsCode = seed.GccHsCode,
            Description = seed.Description,
            DutyRatePct = seed.GccDutyRatePct,
            PermitRules = BuildPermitRules(seed),
            Embedding = BuildEmbedding(seed.Description)
        });

        await db.TariffKnowledgeBases.AddRangeAsync(rows, cancellationToken);
        await db.SaveChangesAsync(cancellationToken);
    }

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

    private static JsonDocument BuildPermitRules(TariffSeed seed)
    {
        var permits = new List<string> { "FORM_M" };
        if (seed.SoncapRequired)
            permits.Add("SONCAP");
        if (seed.NafdacRequired)
            permits.Add("NAFDAC");

        return JsonDocument.Parse(JsonSerializer.Serialize(new
        {
            gcc_hs_code = seed.GccHsCode,
            nigeria_cet_hs_code = seed.NigeriaCetHsCode,
            gcc_duty_rate_pct = seed.GccDutyRatePct,
            nigeria_duty_rate_pct = seed.NigeriaDutyRatePct,
            form_m_required = true,
            soncap_required = seed.SoncapRequired,
            nafdac_required = seed.NafdacRequired,
            required_permits = permits
        }));
    }
}
