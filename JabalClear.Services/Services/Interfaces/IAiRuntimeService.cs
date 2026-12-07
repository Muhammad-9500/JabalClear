using Microsoft.SemanticKernel;
using JabalClear.Shared.Models;

namespace JabalClear.Services.Services.Interfaces;

public interface IAiRuntimeService
{
    AiSettings Settings { get; }
    bool IsMockFallback { get; }
    Kernel? Kernel { get; }
    Kernel? VisionKernel { get; }
}
