namespace MitmStudio.App.Models;

public sealed class UpstreamProxySettings
{
    public bool Enabled { get; set; }

    public string Host { get; set; } = string.Empty;

    public int Port { get; set; } = 8080;

    public string Username { get; set; } = string.Empty;

    public string Password { get; set; } = string.Empty;
}
