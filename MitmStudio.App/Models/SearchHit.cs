namespace MitmStudio.App.Models;

public sealed class SearchHit
{
    public long SessionId { get; init; }

    public string Field { get; init; } = string.Empty;

    public string Host { get; init; } = string.Empty;

    public string Method { get; init; } = string.Empty;

    public string Url { get; init; } = string.Empty;

    public string Preview { get; init; } = string.Empty;
}
