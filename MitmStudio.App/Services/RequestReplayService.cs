using System.Net.Http;
using System.Text;
using MitmStudio.App.Models;

namespace MitmStudio.App.Services;

public static class RequestReplayService
{
    private static readonly HashSet<string> RestrictedHeaders = new(StringComparer.OrdinalIgnoreCase)
    {
        "host",
        "content-length",
        "connection",
        "proxy-connection",
        "transfer-encoding",
        "keep-alive",
        "upgrade",
        "te",
        "trailer"
    };

    public static async Task<CapturedSession> ReplayAsync(CapturedSession source)
    {
        return await ReplayAsync(ReplayRequest.FromSession(source), source.Id, ReplayGroupFor(source));
    }

    public static async Task<CapturedSession> ReplayAsync(ReplayRequest source, long id, string? replayGroupId = null)
    {
        using var client = new HttpClient(new HttpClientHandler
        {
            AllowAutoRedirect = false,
            AutomaticDecompression = System.Net.DecompressionMethods.All
        });

        using var request = new HttpRequestMessage(new HttpMethod(source.Method), source.Url);
        var startedAt = DateTimeOffset.Now;

        if (!string.IsNullOrEmpty(source.Body) && AllowsBody(source.Method))
        {
            var contentType = HarExportService.ParseHeaders(source.Headers)
                .FirstOrDefault(header => string.Equals(header.Name, "content-type", StringComparison.OrdinalIgnoreCase))
                .Value;
            request.Content = new StringContent(source.Body, Encoding.UTF8, contentType ?? "text/plain");
        }

        foreach (var (name, value) in HarExportService.ParseHeaders(source.Headers))
        {
            if (RestrictedHeaders.Contains(name) || string.Equals(name, "content-type", StringComparison.OrdinalIgnoreCase))
            {
                continue;
            }

            if (!request.Headers.TryAddWithoutValidation(name, value))
            {
                request.Content?.Headers.TryAddWithoutValidation(name, value);
            }
        }

        using var response = await client.SendAsync(request);
        var body = await response.Content.ReadAsStringAsync();
        var replay = new CapturedSession(
            id,
            startedAt,
            source.Method,
            source.Url,
            source.Host,
            source.IsHttps)
        {
            StatusCode = (int)response.StatusCode,
            StatusText = response.ReasonPhrase ?? response.StatusCode.ToString(),
            RequestHeaders = source.Headers,
            RequestBody = source.Body,
            ResponseHeaders = FormatResponseHeaders(response),
            ResponseBody = body,
            ResponseBytes = response.Content.Headers.ContentLength ?? body.Length,
            Duration = DateTimeOffset.Now - startedAt,
            IsComplete = true,
            IsReplay = true,
            ReplayGroupId = string.IsNullOrWhiteSpace(replayGroupId) ? ReplayGroupFor(source) : replayGroupId
        };

        return replay;
    }

    public static string ToCurl(CapturedSession session)
    {
        return ToCurl(ReplayRequest.FromSession(session));
    }

    public static string ToCurl(ReplayRequest session)
    {
        var builder = new StringBuilder();
        builder.Append("curl");
        builder.Append(" -X ").Append(Escape(session.Method));

        foreach (var (name, value) in HarExportService.ParseHeaders(session.Headers))
        {
            if (RestrictedHeaders.Contains(name))
            {
                continue;
            }

            builder.Append(" -H ").Append(Escape($"{name}: {value}"));
        }

        if (!string.IsNullOrWhiteSpace(session.Body) && AllowsBody(session.Method))
        {
            builder.Append(" --data-raw ").Append(Escape(session.Body));
        }

        builder.Append(' ').Append(Escape(session.Url));
        return builder.ToString();
    }

    private static bool AllowsBody(string method)
    {
        return method.Equals("POST", StringComparison.OrdinalIgnoreCase)
            || method.Equals("PUT", StringComparison.OrdinalIgnoreCase)
            || method.Equals("PATCH", StringComparison.OrdinalIgnoreCase)
            || method.Equals("DELETE", StringComparison.OrdinalIgnoreCase);
    }

    private static string FormatResponseHeaders(HttpResponseMessage response)
    {
        var builder = new StringBuilder();
        builder.Append("HTTP/").Append(response.Version).Append(' ')
            .Append((int)response.StatusCode).Append(' ')
            .AppendLine(response.ReasonPhrase);

        foreach (var header in response.Headers)
        {
            builder.Append(header.Key).Append(": ").AppendLine(string.Join(", ", header.Value));
        }

        foreach (var header in response.Content.Headers)
        {
            builder.Append(header.Key).Append(": ").AppendLine(string.Join(", ", header.Value));
        }

        return builder.ToString().Trim();
    }

    private static string Escape(string value)
    {
        return "'" + value.Replace("'", "'\"'\"'") + "'";
    }

    public static string ReplayGroupFor(CapturedSession session)
    {
        return string.IsNullOrWhiteSpace(session.ReplayGroupId)
            ? ReplayGroupFor(ReplayRequest.FromSession(session))
            : session.ReplayGroupId;
    }

    public static string ReplayGroupFor(ReplayRequest request)
    {
        return $"{request.Method.ToUpperInvariant()} {request.Url}";
    }
}
