using JabalClear.Services.Services.Interfaces;
using JabalClear.Shared.Models;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Microsoft.SemanticKernel;

namespace JabalClear.Services.Services;

public sealed class AiRuntimeService : IAiRuntimeService
{
    private readonly ILogger<AiRuntimeService> _logger;

    public AiRuntimeService(IOptions<AiSettings> options, ILogger<AiRuntimeService> logger)
    {
        Settings = options.Value;
        _logger = logger;
        Kernel = CreateKernel(Settings, Settings.ModelId);
        VisionKernel = CreateKernel(Settings, Settings.VisionModelId);
        IsMockFallback = Settings.IsMockFallback || Kernel is null || VisionKernel is null;
    }

    public AiSettings Settings { get; }
    public bool IsMockFallback { get; }
    public Kernel? Kernel { get; }
    public Kernel? VisionKernel { get; }

    private Kernel? CreateKernel(AiSettings settings, string modelId)
    {
        if (settings.IsMockFallback)
        {
            _logger.LogInformation("JabalClear is running in deterministic MockFallback mode.");
            return null;
        }

        var builder = Kernel.CreateBuilder();

        if (string.Equals(settings.Provider, "OpenAI", StringComparison.OrdinalIgnoreCase))
        {
            builder.AddOpenAIChatCompletion(
                modelId,
                settings.ApiKey,
                settings.OrganizationId);
        }
        else if (string.Equals(settings.Provider, "AzureOpenAI", StringComparison.OrdinalIgnoreCase))
        {
            if (string.IsNullOrWhiteSpace(settings.AzureEndpoint))
                throw new InvalidOperationException(
                    "AiSettings:AzureEndpoint is required when Provider is AzureOpenAI.");

            builder.AddAzureOpenAIChatCompletion(
                modelId,
                settings.AzureEndpoint,
                settings.ApiKey);
        }
        else
        {
            throw new InvalidOperationException(
                $"Unsupported AiSettings:Provider '{settings.Provider}'. Use OpenAI, AzureOpenAI, or MockFallback.");
        }

        _logger.LogInformation(
            "JabalClear is configured for {Provider} using model {ModelId}; vision model is {VisionModelId}.",
            settings.Provider,
            settings.ModelId,
            settings.VisionModelId);

        return builder.Build();
    }
}
