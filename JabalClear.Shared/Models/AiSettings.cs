namespace JabalClear.Shared.Models;

public sealed class AiSettings
{
    public const string SectionName = "AiSettings";

    public string Provider { get; set; } = "MockFallback";
    public string ApiKey { get; set; } = string.Empty;
    public string ModelId { get; set; } = "gpt-4.1-mini";
    public string VisionModelId { get; set; } = "gpt-4.1-mini";
    public string? AzureEndpoint { get; set; }
    public string? OrganizationId { get; set; }
    public decimal FxRateAedToNgn { get; set; } = 450m;
    public decimal NigeriaVatRatePct { get; set; } = 7.5m;
    public int MaxTariffCandidates { get; set; } = 5;
    public string TesseractDataPath { get; set; } = string.Empty;

    public bool HasApiKey => !string.IsNullOrWhiteSpace(ApiKey);

    public bool IsMockFallback =>
        string.Equals(Provider, "MockFallback", StringComparison.OrdinalIgnoreCase) || !HasApiKey;
}
