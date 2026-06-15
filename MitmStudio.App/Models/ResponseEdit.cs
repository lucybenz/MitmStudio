namespace MitmStudio.App.Models;

public sealed class ResponseEdit
{
    public int StatusCode { get; set; }

    public string StatusText { get; set; } = string.Empty;

    public string Headers { get; set; } = string.Empty;

    public string Body { get; set; } = string.Empty;
}

