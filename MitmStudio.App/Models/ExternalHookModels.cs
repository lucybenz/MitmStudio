namespace MitmStudio.App.Models;

public sealed class ExternalHookRequest
{
    public string Method { get; set; } = string.Empty;

    public string Url { get; set; } = string.Empty;

    public string Host { get; set; } = string.Empty;

    public int StatusCode { get; set; }

    public string StatusText { get; set; } = string.Empty;

    public string RequestHeaders { get; set; } = string.Empty;

    public string RequestBody { get; set; } = string.Empty;

    public string ResponseHeaders { get; set; } = string.Empty;

    public string ResponseBody { get; set; } = string.Empty;
}

public sealed class ExternalHookResponse
{
    public bool? Drop { get; set; }

    public string? Method { get; set; }

    public string? Url { get; set; }

    public string? RequestHeaders { get; set; }

    public string? RequestBody { get; set; }

    public int? StatusCode { get; set; }

    public string? StatusText { get; set; }

    public string? ResponseHeaders { get; set; }

    public string? ResponseBody { get; set; }
}
