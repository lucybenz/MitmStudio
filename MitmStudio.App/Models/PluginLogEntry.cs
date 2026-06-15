namespace MitmStudio.App.Models;

public sealed class PluginLogEntry
{
    public DateTimeOffset Timestamp { get; init; } = DateTimeOffset.Now;

    public string Time => Timestamp.ToLocalTime().ToString("HH:mm:ss.fff");

    public string Source { get; init; } = string.Empty;

    public string Stage { get; init; } = string.Empty;

    public string Method { get; init; } = string.Empty;

    public string Host { get; init; } = string.Empty;

    public string Url { get; init; } = string.Empty;

    public long DurationMs { get; init; }

    public bool Success { get; init; }

    public bool Modified { get; init; }

    public bool Dropped { get; init; }

    public string Result => Dropped ? "Dropped" : Modified ? "Modified" : Success ? "No change" : "Failed";

    public string Message { get; init; } = string.Empty;
}
