namespace MitmStudio.App.Models;

public sealed class ReplayGroupStat
{
    public string Group { get; init; } = string.Empty;

    public int Count { get; init; }

    public int Errors { get; init; }

    public int? LastStatus { get; init; }

    public double AverageDurationMs { get; init; }

    public string AverageDurationText => $"{AverageDurationMs:N0} ms";
}
