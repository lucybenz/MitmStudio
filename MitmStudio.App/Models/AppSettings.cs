namespace MitmStudio.App.Models;

public sealed class AppSettings
{
    public int Port { get; set; } = 8888;

    public bool DecryptSsl { get; set; } = true;

    public List<string> SslPassthroughHosts { get; set; } = [];

    public bool RequestBreakpointsEnabled { get; set; }

    public List<string> RequestBreakpointRules { get; set; } = [];

    public bool ResponseBreakpointsEnabled { get; set; }

    public List<string> ResponseBreakpointRules { get; set; } = [];

    public bool UpstreamProxyEnabled { get; set; }

    public string UpstreamHost { get; set; } = string.Empty;

    public int UpstreamPort { get; set; } = 8080;

    public string UpstreamUsername { get; set; } = string.Empty;

    public string UpstreamPassword { get; set; } = string.Empty;

    public List<RewriteRule> RewriteRules { get; set; } = [];

    public bool ExternalResponseHookEnabled { get; set; }

    public string ExternalResponseHookCommand { get; set; } = string.Empty;

    public bool ExternalRequestHookEnabled { get; set; }

    public string ExternalRequestHookCommand { get; set; } = string.Empty;
}
