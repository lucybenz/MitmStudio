namespace MitmStudio.App.Models;

public sealed class WebSocketMessage
{
    public DateTimeOffset Timestamp { get; init; } = DateTimeOffset.Now;

    public string Time => Timestamp.ToLocalTime().ToString("HH:mm:ss.fff");

    public string Direction { get; init; } = string.Empty;

    public string Host { get; init; } = string.Empty;

    public string Url { get; init; } = string.Empty;

    public string OpCode { get; init; } = string.Empty;

    public int Length { get; init; }

    public string Preview { get; init; } = string.Empty;
}
