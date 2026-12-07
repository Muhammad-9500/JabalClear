namespace JabalClear.Models;

public sealed class ExecutionHistoryViewModel
{
    public Guid ShipmentId { get; init; }
    public IReadOnlyList<ExecutionLogEntryViewModel> Entries { get; init; } = [];
}

public sealed class ExecutionLogEntryViewModel
{
    public string AgentName { get; init; } = string.Empty;
    public string StepAction { get; init; } = string.Empty;
    public int? ExecutionMs { get; init; }
    public DateTime CreatedAt { get; init; }
}
