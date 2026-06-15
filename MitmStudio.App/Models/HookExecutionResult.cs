namespace MitmStudio.App.Models;

public sealed class HookExecutionResult
{
    public ExternalHookResponse? Response { get; init; }

    public bool Success { get; init; }

    public string Error { get; init; } = string.Empty;

    public long DurationMs { get; init; }

    public bool TimedOut { get; init; }
}
