using System.Text.Json;

namespace MitmStudio.App.Services;

public static class BodyFormatService
{
    public static string PrettyJson(string value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return string.Empty;
        }

        using var document = JsonDocument.Parse(value);
        return JsonSerializer.Serialize(document.RootElement, new JsonSerializerOptions
        {
            WriteIndented = true
        });
    }

    public static bool LooksLikeJson(string headers, string body)
    {
        if (headers.Contains("application/json", StringComparison.OrdinalIgnoreCase)
            || headers.Contains("+json", StringComparison.OrdinalIgnoreCase))
        {
            return true;
        }

        var trimmed = body.TrimStart();
        return trimmed.StartsWith('{') || trimmed.StartsWith('[');
    }
}
