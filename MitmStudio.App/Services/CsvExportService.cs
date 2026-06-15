using System.Text;
using MitmStudio.App.Models;
using File = System.IO.File;

namespace MitmStudio.App.Services;

public static class CsvExportService
{
    public static async Task ExportAsync(IEnumerable<CapturedSession> sessions, string filePath)
    {
        var builder = new StringBuilder();
        builder.AppendLine("Id,Time,Source,Protocol,Method,Status,DurationMs,Bytes,Host,Url,Note");

        foreach (var session in sessions.OrderBy(session => session.Id))
        {
            builder.Append(session.Id).Append(',');
            builder.Append(Escape(session.StartedAt.ToString("O"))).Append(',');
            builder.Append(Escape(session.Source)).Append(',');
            builder.Append(Escape(session.Scheme)).Append(',');
            builder.Append(Escape(session.Method)).Append(',');
            builder.Append(session.StatusCode?.ToString() ?? string.Empty).Append(',');
            builder.Append(session.Duration?.TotalMilliseconds.ToString("F0") ?? string.Empty).Append(',');
            builder.Append(session.ResponseBytes?.ToString() ?? string.Empty).Append(',');
            builder.Append(Escape(session.Host)).Append(',');
            builder.Append(Escape(session.Url)).Append(',');
            builder.AppendLine(Escape(session.Note));
        }

        await File.WriteAllTextAsync(filePath, builder.ToString(), Encoding.UTF8);
    }

    private static string Escape(string? value)
    {
        value ??= string.Empty;
        return "\"" + value.Replace("\"", "\"\"") + "\"";
    }
}
