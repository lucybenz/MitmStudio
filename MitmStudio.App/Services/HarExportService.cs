using System.Text.Json;
using MitmStudio.App.Models;
using File = System.IO.File;

namespace MitmStudio.App.Services;

public static class HarExportService
{
    public static async Task ExportAsync(IEnumerable<CapturedSession> sessions, string filePath)
    {
        var entries = sessions
            .OrderBy(session => session.StartedAt)
            .Select(ToHarEntry)
            .ToArray();

        var har = new
        {
            log = new
            {
                version = "1.2",
                creator = new
                {
                    name = "MitmStudio",
                    version = "0.1.0"
                },
                entries
            }
        };

        var options = new JsonSerializerOptions
        {
            WriteIndented = true
        };

        await File.WriteAllTextAsync(filePath, JsonSerializer.Serialize(har, options));
    }

    private static object ToHarEntry(CapturedSession session)
    {
        return new
        {
            startedDateTime = session.StartedAt.ToUniversalTime().ToString("O"),
            time = session.Duration?.TotalMilliseconds ?? 0,
            request = new
            {
                method = session.Method,
                url = session.Url,
                httpVersion = "HTTP/1.1",
                headers = ParseHeaders(session.RequestHeaders),
                queryString = ParseQuery(session.Url),
                cookies = Array.Empty<object>(),
                headersSize = session.RequestHeaders.Length,
                bodySize = session.RequestBody.Length,
                postData = string.IsNullOrEmpty(session.RequestBody)
                    ? null
                    : new
                    {
                        mimeType = HeaderValue(session.RequestHeaders, "content-type") ?? "text/plain",
                        text = session.RequestBody
                    }
            },
            response = new
            {
                status = session.StatusCode ?? 0,
                statusText = session.StatusText,
                httpVersion = "HTTP/1.1",
                headers = ParseHeaders(session.ResponseHeaders),
                cookies = Array.Empty<object>(),
                content = new
                {
                    size = session.ResponseBody.Length,
                    mimeType = HeaderValue(session.ResponseHeaders, "content-type") ?? "text/plain",
                    text = session.ResponseBody
                },
                redirectURL = HeaderValue(session.ResponseHeaders, "location") ?? string.Empty,
                headersSize = session.ResponseHeaders.Length,
                bodySize = session.ResponseBody.Length
            },
            cache = new { },
            timings = new
            {
                send = 0,
                wait = session.Duration?.TotalMilliseconds ?? 0,
                receive = 0
            }
        };
    }

    public static IReadOnlyList<(string Name, string Value)> ParseHeaders(string headerText)
    {
        if (string.IsNullOrWhiteSpace(headerText))
        {
            return [];
        }

        var headers = new List<(string Name, string Value)>();
        foreach (var line in SplitLines(headerText))
        {
            var index = line.IndexOf(':');
            if (index <= 0)
            {
                continue;
            }

            headers.Add((line[..index].Trim(), line[(index + 1)..].Trim()));
        }

        return headers;
    }

    private static object[] ParseQuery(string url)
    {
        if (!Uri.TryCreate(url, UriKind.Absolute, out var uri) || string.IsNullOrWhiteSpace(uri.Query))
        {
            return [];
        }

        return uri.Query.TrimStart('?')
            .Split('&', StringSplitOptions.RemoveEmptyEntries)
            .Select(part =>
            {
                var pieces = part.Split('=', 2);
                return new
                {
                    name = Uri.UnescapeDataString(pieces[0]),
                    value = pieces.Length > 1 ? Uri.UnescapeDataString(pieces[1]) : string.Empty
                };
            })
            .Cast<object>()
            .ToArray();
    }

    private static string? HeaderValue(string headerText, string name)
    {
        return ParseHeaders(headerText)
            .FirstOrDefault(header => string.Equals(header.Name, name, StringComparison.OrdinalIgnoreCase))
            .Value;
    }

    private static IEnumerable<string> SplitLines(string value)
    {
        return value.Split(["\r\n", "\n"], StringSplitOptions.RemoveEmptyEntries);
    }
}
