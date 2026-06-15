namespace MitmStudio.App.Models;

public sealed class ReplayRequest
{
    public string Method { get; set; } = "GET";

    public string Url { get; set; } = string.Empty;

    public string Headers { get; set; } = string.Empty;

    public string Body { get; set; } = string.Empty;

    public bool IsHttps { get; set; }

    public string Host
    {
        get
        {
            return Uri.TryCreate(Url, UriKind.Absolute, out var uri) ? uri.Host : string.Empty;
        }
    }

    public static ReplayRequest FromSession(CapturedSession session)
    {
        return new ReplayRequest
        {
            Method = session.Method,
            Url = session.Url,
            Headers = session.RequestHeaders,
            Body = session.RequestBody,
            IsHttps = session.IsHttps
        };
    }
}
