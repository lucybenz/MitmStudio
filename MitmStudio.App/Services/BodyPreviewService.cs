using System.Text;

namespace MitmStudio.App.Services;

public static class BodyPreviewService
{
    private const int MaxTextChars = 100_000;
    private const int MaxHexBytes = 4096;

    public static string CreatePreview(byte[]? bytes, string headers)
    {
        if (bytes is null || bytes.Length == 0)
        {
            return string.Empty;
        }

        if (IsTextual(headers, bytes))
        {
            var text = DecodeText(bytes);
            if (text.Length <= MaxTextChars)
            {
                return text;
            }

            return text[..MaxTextChars] + Environment.NewLine + $"[truncated at {MaxTextChars:N0} characters]";
        }

        var builder = new StringBuilder();
        builder.AppendLine($"[binary body: {bytes.Length:N0} bytes]");
        builder.AppendLine("[hex preview]");

        var count = Math.Min(bytes.Length, MaxHexBytes);
        for (var offset = 0; offset < count; offset += 16)
        {
            var row = bytes.Skip(offset).Take(16).ToArray();
            builder.Append(offset.ToString("X8")).Append("  ");
            builder.Append(string.Join(' ', row.Select(value => value.ToString("X2"))).PadRight(47));
            builder.Append("  ");
            builder.AppendLine(new string(row.Select(value => value is >= 32 and <= 126 ? (char)value : '.').ToArray()));
        }

        if (bytes.Length > MaxHexBytes)
        {
            builder.AppendLine($"[hex preview truncated at {MaxHexBytes:N0} bytes]");
        }

        return builder.ToString();
    }

    private static bool IsTextual(string headers, byte[] bytes)
    {
        var lower = headers.ToLowerInvariant();
        if (lower.Contains("text/")
            || lower.Contains("application/json")
            || lower.Contains("+json")
            || lower.Contains("application/xml")
            || lower.Contains("+xml")
            || lower.Contains("application/javascript")
            || lower.Contains("application/x-www-form-urlencoded"))
        {
            return true;
        }

        var sample = bytes.Take(Math.Min(bytes.Length, 512)).ToArray();
        if (sample.Length == 0)
        {
            return true;
        }

        var controlCount = sample.Count(value => value < 9 || (value > 13 && value < 32));
        return controlCount <= sample.Length * 0.05;
    }

    private static string DecodeText(byte[] bytes)
    {
        try
        {
            return Encoding.UTF8.GetString(bytes);
        }
        catch
        {
            return Encoding.Default.GetString(bytes);
        }
    }
}

