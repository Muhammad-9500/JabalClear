using System.Text.Json;
using JabalClear.Data.Enums;

namespace JabalClear.Data.Entities;

public class TariffKnowledgeBase
{
    public int Id { get; set; }
    public JurisdictionType Jurisdiction { get; set; }
    public string HsCode { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public decimal DutyRatePct { get; set; }
    public JsonDocument? PermitRules { get; set; }
    public double[]? Embedding { get; set; }
}
