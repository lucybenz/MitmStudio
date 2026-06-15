namespace MitmStudio.App.Models;

public sealed class InterceptDecision
{
    public bool Drop { get; init; }

    public string Headers { get; init; } = string.Empty;

    public string Body { get; init; } = string.Empty;
}

