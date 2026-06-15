namespace MitmStudio.App.Models;

public sealed class HostStat
{
    public string Host { get; init; } = string.Empty;

    public int Count { get; init; }

    public int Errors { get; init; }

    public long Bytes { get; init; }

    public double AverageDurationMs { get; init; }

    public string BytesText => FormatBytes(Bytes);

    public string AverageDurationText => $"{AverageDurationMs:N0} ms";

    private static string FormatBytes(long bytes)
    {
        string[] units = ["B", "KB", "MB", "GB"];
        var size = (double)bytes;
        var unit = 0;
        while (size >= 1024 && unit < units.Length - 1)
        {
            size /= 1024;
            unit++;
        }

        return unit == 0 ? $"{bytes} B" : $"{size:N1} {units[unit]}";
    }
}

