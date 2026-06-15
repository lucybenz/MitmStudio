using System.Collections.Concurrent;
using System.Net;
using System.Text;
using MitmStudio.App.Models;
using Titanium.Web.Proxy;
using Titanium.Web.Proxy.EventArguments;
using Titanium.Web.Proxy.Models;

namespace MitmStudio.App.Services;

public sealed class ProxyCaptureService : IDisposable
{
    private readonly ConcurrentDictionary<Guid, CapturedSession> _sessionsByKey = new();
    private readonly object _stateLock = new();
    private ExplicitProxyEndPoint? _endPoint;
    private IReadOnlyList<string> _sslPassthroughHosts = [];
    private IReadOnlyList<string> _interceptRules = [];
    private IReadOnlyList<string> _responseInterceptRules = [];
    private UpstreamProxySettings _upstreamProxySettings = new();
    private IReadOnlyList<RewriteRule> _rewriteRules = [];
    private bool _externalResponseHookEnabled;
    private string _externalResponseHookCommand = string.Empty;
    private bool _externalRequestHookEnabled;
    private string _externalRequestHookCommand = string.Empty;
    private IReadOnlyList<PluginManifest> _plugins = [];
    private long _nextId;
    private ProxyServer? _proxyServer;
    private bool _disposed;

    public event EventHandler<CapturedSession>? SessionStarted;
    public event EventHandler<CapturedSession>? SessionUpdated;
    public event EventHandler<InterceptedRequest>? RequestIntercepted;
    public event EventHandler<InterceptedResponse>? ResponseIntercepted;
    public event EventHandler<WebSocketMessage>? WebSocketMessageCaptured;
    public event EventHandler<PluginLogEntry>? PluginLogCaptured;
    public event EventHandler<string>? StatusChanged;

    public bool IsRunning { get; private set; }

    public bool IsCapturePaused { get; set; }

    public bool IsInterceptEnabled { get; private set; }

    public bool IsResponseInterceptEnabled { get; private set; }

    public int Port { get; private set; } = 8888;

    public IReadOnlyList<string> SslPassthroughHosts => _sslPassthroughHosts;

    public IReadOnlyList<string> InterceptRules => _interceptRules;

    public IReadOnlyList<string> ResponseInterceptRules => _responseInterceptRules;

    public UpstreamProxySettings UpstreamProxySettings => _upstreamProxySettings;

    public IReadOnlyList<RewriteRule> RewriteRules => _rewriteRules;

    public bool ExternalResponseHookEnabled => _externalResponseHookEnabled;

    public string ExternalResponseHookCommand => _externalResponseHookCommand;

    public bool ExternalRequestHookEnabled => _externalRequestHookEnabled;

    public string ExternalRequestHookCommand => _externalRequestHookCommand;

    public IReadOnlyList<PluginManifest> Plugins => _plugins;

    public void SetInterceptSettings(bool enabled, IEnumerable<string> rules)
    {
        IsInterceptEnabled = enabled;
        _interceptRules = rules
            .Select(rule => rule.Trim())
            .Where(rule => !string.IsNullOrWhiteSpace(rule))
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToArray();

        StatusChanged?.Invoke(this, enabled
            ? $"Breakpoints enabled: {(_interceptRules.Count == 0 ? "all requests" : $"{_interceptRules.Count} rule(s)")}"
            : "Breakpoints disabled.");
    }

    public void SetResponseInterceptSettings(bool enabled, IEnumerable<string> rules)
    {
        IsResponseInterceptEnabled = enabled;
        _responseInterceptRules = rules
            .Select(rule => rule.Trim())
            .Where(rule => !string.IsNullOrWhiteSpace(rule))
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToArray();

        StatusChanged?.Invoke(this, enabled
            ? $"Response breakpoints enabled: {(_responseInterceptRules.Count == 0 ? "all responses" : $"{_responseInterceptRules.Count} rule(s)")}"
            : "Response breakpoints disabled.");
    }

    public void SetSslPassthroughHosts(IEnumerable<string> hosts)
    {
        _sslPassthroughHosts = hosts
            .Select(host => host.Trim())
            .Where(host => !string.IsNullOrWhiteSpace(host))
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToArray();

        StatusChanged?.Invoke(this, _sslPassthroughHosts.Count == 0
            ? "SSL passthrough list cleared."
            : $"SSL passthrough list updated: {_sslPassthroughHosts.Count} host rule(s).");
    }

    public void SetUpstreamProxy(UpstreamProxySettings settings)
    {
        _upstreamProxySettings = settings;
        ApplyUpstreamProxy(_proxyServer);
        StatusChanged?.Invoke(this, settings.Enabled
            ? $"Upstream proxy enabled: {settings.Host}:{settings.Port}"
            : "Upstream proxy disabled.");
    }

    public void SetRewriteRules(IEnumerable<RewriteRule> rules)
    {
        _rewriteRules = rules.Select(rule => new RewriteRule
        {
            Enabled = rule.Enabled,
            Match = rule.Match,
            Target = rule.Target,
            Action = rule.Action,
            Name = rule.Name,
            Value = rule.Value
        }).ToArray();

        StatusChanged?.Invoke(this, $"Rewrite rules updated: {_rewriteRules.Count(rule => rule.Enabled)} active.");
    }

    public void SetExternalResponseHook(bool enabled, string command)
    {
        _externalResponseHookEnabled = enabled;
        _externalResponseHookCommand = command;
        StatusChanged?.Invoke(this, enabled ? "External response hook enabled." : "External response hook disabled.");
    }

    public void SetExternalRequestHook(bool enabled, string command)
    {
        _externalRequestHookEnabled = enabled;
        _externalRequestHookCommand = command;
        StatusChanged?.Invoke(this, enabled ? "External request hook enabled." : "External request hook disabled.");
    }

    public void ReloadPlugins()
    {
        PluginService.EnsureBuiltInPlugins();
        _plugins = PluginService.LoadPlugins();
        StatusChanged?.Invoke(this, $"Plugins loaded: {_plugins.Count(plugin => plugin.Enabled)} enabled / {_plugins.Count} total.");
    }

    public async Task StartAsync(int port, bool decryptSsl)
    {
        ThrowIfDisposed();

        lock (_stateLock)
        {
            if (IsRunning)
            {
                return;
            }
        }

        var proxyServer = new ProxyServer
        {
            ForwardToUpstreamGateway = true
        };
        ApplyUpstreamProxy(proxyServer);

        proxyServer.CertificateManager.RootCertificateName = "MitmStudio Root CA";
        proxyServer.CertificateManager.RootCertificateIssuerName = "MitmStudio";
        proxyServer.CertificateManager.EnsureRootCertificate();

        proxyServer.BeforeRequest += OnBeforeRequest;
        proxyServer.BeforeResponse += OnBeforeResponse;

        var endPoint = new ExplicitProxyEndPoint(IPAddress.Loopback, port, decryptSsl);
        endPoint.BeforeTunnelConnectRequest += OnBeforeTunnelConnectRequest;
        proxyServer.AddEndPoint(endPoint);
        proxyServer.Start();

        lock (_stateLock)
        {
            _proxyServer = proxyServer;
            _endPoint = endPoint;
            Port = port;
            IsRunning = true;
        }

        StatusChanged?.Invoke(this, $"Listening on 127.0.0.1:{port}. Configure your browser or app proxy manually.");
        await Task.CompletedTask;
    }

    public Task StopAsync()
    {
        lock (_stateLock)
        {
            if (!IsRunning || _proxyServer is null)
            {
                return Task.CompletedTask;
            }

            _proxyServer.BeforeRequest -= OnBeforeRequest;
            _proxyServer.BeforeResponse -= OnBeforeResponse;
            if (_endPoint is not null)
            {
                _endPoint.BeforeTunnelConnectRequest -= OnBeforeTunnelConnectRequest;
            }
            _proxyServer.Stop();
            _proxyServer.Dispose();
            _proxyServer = null;
            _endPoint = null;
            IsRunning = false;
        }

        StatusChanged?.Invoke(this, "Stopped.");
        return Task.CompletedTask;
    }

    public void TrustRootCertificate()
    {
        ThrowIfDisposed();

        var server = _proxyServer ?? CreateCertificateOnlyServer();
        server.CertificateManager.EnsureRootCertificate();
        server.CertificateManager.TrustRootCertificate(true);
        StatusChanged?.Invoke(this, "Root certificate trust was requested. Windows may show an elevation prompt.");

        if (!IsRunning)
        {
            server.Dispose();
        }
    }

    public void SetAsSystemProxy()
    {
        ThrowIfDisposed();
        if (_proxyServer is null || _endPoint is null)
        {
            throw new InvalidOperationException("Start the proxy before enabling system proxy.");
        }

        _proxyServer.SetAsSystemProxy(_endPoint, ProxyProtocolType.AllHttp);
        StatusChanged?.Invoke(this, $"System proxy enabled for 127.0.0.1:{Port}.");
    }

    public void RestoreSystemProxy()
    {
        ThrowIfDisposed();
        if (_proxyServer is null)
        {
            using var server = new ProxyServer();
            server.RestoreOriginalProxySettings();
        }
        else
        {
            _proxyServer.RestoreOriginalProxySettings();
        }

        StatusChanged?.Invoke(this, "System proxy settings restored.");
    }

    public void Dispose()
    {
        if (_disposed)
        {
            return;
        }

        StopAsync().GetAwaiter().GetResult();
        _disposed = true;
    }

    private async Task OnBeforeRequest(object sender, SessionEventArgs e)
    {
        if (IsCapturePaused)
        {
            return;
        }

        var request = e.HttpClient.Request;
        var requestBody = await TryReadRequestBody(e);
        requestBody = ApplyRequestRewriteRules(e, requestBody);
        var pluginRequestResult = await ApplyPluginRequestHooks(e, requestBody);
        if (pluginRequestResult.Drop)
        {
            e.GenericResponse("Dropped by MitmStudio plugin.", HttpStatusCode.Forbidden, new Dictionary<string, Titanium.Web.Proxy.Models.HttpHeader>(), true);
            StatusChanged?.Invoke(this, $"Plugin dropped: {request.Method} {request.Url}");
            return;
        }

        requestBody = pluginRequestResult.Body;
        var requestHookResult = await ApplyExternalRequestHook(e, requestBody);
        if (requestHookResult.Drop)
        {
            e.GenericResponse("Dropped by MitmStudio request hook.", HttpStatusCode.Forbidden, new Dictionary<string, Titanium.Web.Proxy.Models.HttpHeader>(), true);
            StatusChanged?.Invoke(this, $"Request hook dropped: {request.Method} {request.Url}");
            return;
        }

        requestBody = requestHookResult.Body;

        if (IsInterceptEnabled && ShouldIntercept(request.Url, request.RequestUri.Host))
        {
            var intercepted = new InterceptedRequest(new ReplayRequest
            {
                Method = request.Method,
                Url = request.Url,
                Headers = FormatHeaders(request.HeaderText),
                Body = requestBody,
                IsHttps = e.IsHttps
            });

            RequestIntercepted?.Invoke(this, intercepted);
            var decision = await WaitForInterceptDecision(intercepted);

            if (decision.Drop)
            {
                e.GenericResponse("Dropped by MitmStudio breakpoint.", HttpStatusCode.Forbidden, new Dictionary<string, Titanium.Web.Proxy.Models.HttpHeader>(), true);
                StatusChanged?.Invoke(this, $"Dropped intercepted request: {request.Method} {request.Url}");
                return;
            }

            ApplyRequestEdits(e, decision);
            requestBody = decision.Body;
        }

        var key = Guid.NewGuid();
        if (request.UpgradeToWebSocket)
        {
            AttachWebSocketCapture(e, request.Url, request.RequestUri.Host);
        }

        var session = new CapturedSession(
            Interlocked.Increment(ref _nextId),
            DateTimeOffset.Now,
            request.Method,
            request.Url,
            request.RequestUri.Host,
            e.IsHttps);

        session.RequestHeaders = FormatHeaders(request.HeaderText);
        session.RequestBody = requestBody;
        e.UserData = key;
        _sessionsByKey[key] = session;

        SessionStarted?.Invoke(this, session);
    }

    private Task OnBeforeTunnelConnectRequest(object sender, TunnelConnectSessionEventArgs e)
    {
        var host = e.HttpClient.Request.RequestUri.Host;
        if (ShouldBypassSsl(host))
        {
            e.DecryptSsl = false;
            StatusChanged?.Invoke(this, $"SSL passthrough: {host}");
        }

        return Task.CompletedTask;
    }

    private async Task OnBeforeResponse(object sender, SessionEventArgs e)
    {
        if (e.UserData is not Guid key || !_sessionsByKey.TryRemove(key, out var session))
        {
            return;
        }

        var response = e.HttpClient.Response;
        session.StatusCode = response.StatusCode;
        session.StatusText = response.StatusDescription;
        session.ResponseBytes = response.ContentLength >= 0 ? response.ContentLength : null;
        session.ResponseHeaders = FormatHeaders(response.HeaderText);
        var responseBody = await TryReadResponseBody(e);
        responseBody = ApplyResponseRewriteRules(e, session, responseBody);
        responseBody = await ApplyPluginResponseHooks(e, session, responseBody);
        responseBody = await ApplyExternalResponseHook(e, session, responseBody);

        if (IsResponseInterceptEnabled && ShouldInterceptResponse(session, response.StatusCode))
        {
            var edit = new ResponseEdit
            {
                StatusCode = response.StatusCode,
                StatusText = response.StatusDescription,
                Headers = FormatHeaders(response.HeaderText),
                Body = responseBody
            };
            var intercepted = new InterceptedResponse(session, edit);
            ResponseIntercepted?.Invoke(this, intercepted);
            edit = await WaitForResponseDecision(intercepted);
            ApplyResponseEdits(e, edit);
            session.StatusCode = edit.StatusCode;
            session.StatusText = edit.StatusText;
            session.ResponseHeaders = edit.Headers;
            responseBody = edit.Body;
            session.ResponseBytes = Encoding.UTF8.GetByteCount(edit.Body);
        }

        session.ResponseBody = responseBody;
        session.Duration = DateTimeOffset.Now - session.StartedAt;
        session.IsComplete = true;

        SessionUpdated?.Invoke(this, session);
    }

    private static async Task<string> TryReadRequestBody(SessionEventArgs e)
    {
        try
        {
            if (!e.HttpClient.Request.HasBody)
            {
                return string.Empty;
            }

            e.HttpClient.Request.KeepBody = true;
            return BodyPreviewService.CreatePreview(await e.GetRequestBody(), FormatHeaders(e.HttpClient.Request.HeaderText));
        }
        catch (Exception ex)
        {
            return $"[request body unavailable: {ex.Message}]";
        }
    }

    private static async Task<string> TryReadResponseBody(SessionEventArgs e)
    {
        try
        {
            if (!e.HttpClient.Response.HasBody)
            {
                return string.Empty;
            }

            e.HttpClient.Response.KeepBody = true;
            return BodyPreviewService.CreatePreview(await e.GetResponseBody(), FormatHeaders(e.HttpClient.Response.HeaderText));
        }
        catch (Exception ex)
        {
            return $"[response body unavailable: {ex.Message}]";
        }
    }

    private static string FormatHeaders(string? headerText)
    {
        return string.IsNullOrWhiteSpace(headerText) ? string.Empty : headerText.Trim();
    }

    private static async Task<InterceptDecision> WaitForInterceptDecision(InterceptedRequest intercepted)
    {
        var completed = await Task.WhenAny(intercepted.Completion.Task, Task.Delay(TimeSpan.FromMinutes(5)));
        if (completed == intercepted.Completion.Task)
        {
            return await intercepted.Completion.Task;
        }

        return new InterceptDecision
        {
            Drop = false,
            Headers = intercepted.Request.Headers,
            Body = intercepted.Request.Body
        };
    }

    private static async Task<ResponseEdit> WaitForResponseDecision(InterceptedResponse intercepted)
    {
        var completed = await Task.WhenAny(intercepted.Completion.Task, Task.Delay(TimeSpan.FromMinutes(5)));
        if (completed == intercepted.Completion.Task)
        {
            return await intercepted.Completion.Task;
        }

        return intercepted.Edit;
    }

    private static void ApplyRequestEdits(SessionEventArgs e, InterceptDecision decision)
    {
        var request = e.HttpClient.Request;

        if (decision.Headers != FormatHeaders(request.HeaderText))
        {
            request.Headers.Clear();
            foreach (var (name, value) in HarExportService.ParseHeaders(decision.Headers))
            {
                if (IsRestrictedEditableHeader(name))
                {
                    continue;
                }

                request.Headers.AddHeader(name, value);
            }
        }

        if (!BodyPreviewLooksBinary(decision.Body) && decision.Body != request.BodyString)
        {
            e.SetRequestBodyString(decision.Body);
        }
    }

    private static void ApplyResponseEdits(SessionEventArgs e, ResponseEdit edit)
    {
        var response = e.HttpClient.Response;
        response.StatusCode = edit.StatusCode;
        response.StatusDescription = edit.StatusText;

        if (edit.Headers != FormatHeaders(response.HeaderText))
        {
            response.Headers.Clear();
            foreach (var (name, value) in HarExportService.ParseHeaders(edit.Headers))
            {
                if (IsRestrictedEditableHeader(name))
                {
                    continue;
                }

                response.Headers.AddHeader(name, value);
            }
        }

        if (!BodyPreviewLooksBinary(edit.Body) && edit.Body != response.BodyString)
        {
            e.SetResponseBodyString(edit.Body);
        }
    }

    private static bool BodyPreviewLooksBinary(string body)
    {
        return body.StartsWith("[binary body:", StringComparison.OrdinalIgnoreCase);
    }

    private string ApplyRequestRewriteRules(SessionEventArgs e, string body)
    {
        var request = e.HttpClient.Request;
        foreach (var rule in _rewriteRules.Where(rule => RuleApplies(rule, "Request", request.Url, request.RequestUri.Host, request.Method, null)))
        {
            switch (rule.Action)
            {
                case "SetHeader":
                    request.Headers.RemoveHeader(rule.Name);
                    request.Headers.AddHeader(rule.Name, rule.Value);
                    break;
                case "RemoveHeader":
                    request.Headers.RemoveHeader(rule.Name);
                    break;
                case "ReplaceBodyText" when !BodyPreviewLooksBinary(body):
                    body = body.Replace(rule.Name, rule.Value, StringComparison.Ordinal);
                    e.SetRequestBodyString(body);
                    break;
                case "ReplaceUrlText":
                    var newUrl = request.Url.Replace(rule.Name, rule.Value, StringComparison.Ordinal);
                    if (Uri.TryCreate(newUrl, UriKind.Absolute, out _))
                    {
                        request.Url = newUrl;
                    }
                    break;
            }
        }

        return body;
    }

    private async Task<(bool Drop, string Body)> ApplyExternalRequestHook(SessionEventArgs e, string body)
    {
        if (!_externalRequestHookEnabled || string.IsNullOrWhiteSpace(_externalRequestHookCommand) || BodyPreviewLooksBinary(body))
        {
            return (false, body);
        }

        var request = e.HttpClient.Request;
        var result = await ExternalHookService.RunRequestHookDetailedAsync(_externalRequestHookCommand, new ExternalHookRequest
        {
            Method = request.Method,
            Url = request.Url,
            Host = request.RequestUri.Host,
            StatusCode = 0,
            RequestHeaders = FormatHeaders(request.HeaderText),
            RequestBody = body
        });
        LogHookExecution("External request hook", "Request", request.Method, request.RequestUri.Host, request.Url, result);
        var hookResponse = result.Response;

        if (hookResponse is null)
        {
            return (false, body);
        }

        if (hookResponse.Drop == true)
        {
            return (true, body);
        }

        if (!string.IsNullOrWhiteSpace(hookResponse.Method))
        {
            request.Method = hookResponse.Method;
        }

        if (!string.IsNullOrWhiteSpace(hookResponse.Url) && Uri.TryCreate(hookResponse.Url, UriKind.Absolute, out _))
        {
            request.Url = hookResponse.Url;
        }

        if (hookResponse.RequestHeaders is not null)
        {
            request.Headers.Clear();
            foreach (var (name, value) in HarExportService.ParseHeaders(hookResponse.RequestHeaders))
            {
                if (!IsRestrictedEditableHeader(name))
                {
                    request.Headers.AddHeader(name, value);
                }
            }
        }

        if (hookResponse.RequestBody is not null)
        {
            e.SetRequestBodyString(hookResponse.RequestBody);
            body = hookResponse.RequestBody;
        }

        return (false, body);
    }

    private async Task<(bool Drop, string Body)> ApplyPluginRequestHooks(SessionEventArgs e, string body)
    {
        foreach (var plugin in _plugins.Where(plugin => plugin.Enabled && !string.IsNullOrWhiteSpace(plugin.RequestHook)))
        {
            var result = await ApplyRequestHookCommand(e, body, PluginService.ResolveCommand(plugin, plugin.RequestHook), PluginDisplayName(plugin));
            if (result.Drop)
            {
                return result;
            }

            body = result.Body;
        }

        return (false, body);
    }

    private async Task<(bool Drop, string Body)> ApplyRequestHookCommand(SessionEventArgs e, string body, string command, string source)
    {
        if (string.IsNullOrWhiteSpace(command) || BodyPreviewLooksBinary(body))
        {
            return (false, body);
        }

        var request = e.HttpClient.Request;
        var result = await ExternalHookService.RunRequestHookDetailedAsync(command, new ExternalHookRequest
        {
            Method = request.Method,
            Url = request.Url,
            Host = request.RequestUri.Host,
            StatusCode = 0,
            RequestHeaders = FormatHeaders(request.HeaderText),
            RequestBody = body
        });
        LogHookExecution(source, "Request", request.Method, request.RequestUri.Host, request.Url, result);
        var hookResponse = result.Response;

        if (hookResponse is null)
        {
            return (false, body);
        }

        if (hookResponse.Drop == true)
        {
            return (true, body);
        }

        ApplyRequestHookResponse(e, hookResponse, ref body);
        return (false, body);
    }

    private static void ApplyRequestHookResponse(SessionEventArgs e, ExternalHookResponse hookResponse, ref string body)
    {
        var request = e.HttpClient.Request;

        if (!string.IsNullOrWhiteSpace(hookResponse.Method))
        {
            request.Method = hookResponse.Method;
        }

        if (!string.IsNullOrWhiteSpace(hookResponse.Url) && Uri.TryCreate(hookResponse.Url, UriKind.Absolute, out _))
        {
            request.Url = hookResponse.Url;
        }

        if (hookResponse.RequestHeaders is not null)
        {
            request.Headers.Clear();
            foreach (var (name, value) in HarExportService.ParseHeaders(hookResponse.RequestHeaders))
            {
                if (!IsRestrictedEditableHeader(name))
                {
                    request.Headers.AddHeader(name, value);
                }
            }
        }

        if (hookResponse.RequestBody is not null)
        {
            e.SetRequestBodyString(hookResponse.RequestBody);
            body = hookResponse.RequestBody;
        }
    }

    private string ApplyResponseRewriteRules(SessionEventArgs e, CapturedSession session, string body)
    {
        var response = e.HttpClient.Response;
        foreach (var rule in _rewriteRules.Where(rule => RuleApplies(rule, "Response", session.Url, session.Host, session.Method, response.StatusCode)))
        {
            switch (rule.Action)
            {
                case "SetHeader":
                    response.Headers.RemoveHeader(rule.Name);
                    response.Headers.AddHeader(rule.Name, rule.Value);
                    session.ResponseHeaders = FormatHeaders(response.HeaderText);
                    break;
                case "RemoveHeader":
                    response.Headers.RemoveHeader(rule.Name);
                    session.ResponseHeaders = FormatHeaders(response.HeaderText);
                    break;
                case "ReplaceBodyText" when !BodyPreviewLooksBinary(body):
                    body = body.Replace(rule.Name, rule.Value, StringComparison.Ordinal);
                    e.SetResponseBodyString(body);
                    break;
                case "SetStatusCode" when int.TryParse(rule.Value, out var statusCode):
                    response.StatusCode = statusCode;
                    session.StatusCode = statusCode;
                    break;
                case "MapLocalFile" when System.IO.File.Exists(rule.Value):
                    var localBody = System.IO.File.ReadAllText(rule.Value);
                    body = localBody;
                    e.SetResponseBodyString(localBody);
                    session.ResponseBytes = Encoding.UTF8.GetByteCount(localBody);
                    if (!string.IsNullOrWhiteSpace(rule.Name))
                    {
                        response.Headers.RemoveHeader("content-type");
                        response.Headers.AddHeader("content-type", rule.Name);
                        session.ResponseHeaders = FormatHeaders(response.HeaderText);
                    }
                    break;
            }
        }

        return body;
    }

    private async Task<string> ApplyExternalResponseHook(SessionEventArgs e, CapturedSession session, string body)
    {
        if (!_externalResponseHookEnabled || string.IsNullOrWhiteSpace(_externalResponseHookCommand) || BodyPreviewLooksBinary(body))
        {
            return body;
        }

        var result = await ExternalHookService.RunResponseHookDetailedAsync(_externalResponseHookCommand, new ExternalHookRequest
        {
            Method = session.Method,
            Url = session.Url,
            Host = session.Host,
            StatusCode = session.StatusCode ?? e.HttpClient.Response.StatusCode,
            StatusText = session.StatusText,
            RequestHeaders = session.RequestHeaders,
            RequestBody = session.RequestBody,
            ResponseHeaders = session.ResponseHeaders,
            ResponseBody = body
        });
        LogHookExecution("External response hook", "Response", session.Method, session.Host, session.Url, result);
        var hookResponse = result.Response;

        if (hookResponse is null)
        {
            return body;
        }

        return ApplyResponseHookResponse(e, session, body, hookResponse);
    }

    private async Task<string> ApplyPluginResponseHooks(SessionEventArgs e, CapturedSession session, string body)
    {
        foreach (var plugin in _plugins.Where(plugin => plugin.Enabled && !string.IsNullOrWhiteSpace(plugin.ResponseHook)))
        {
            body = await ApplyResponseHookCommand(e, session, body, PluginService.ResolveCommand(plugin, plugin.ResponseHook), PluginDisplayName(plugin));
        }

        return body;
    }

    private async Task<string> ApplyResponseHookCommand(SessionEventArgs e, CapturedSession session, string body, string command, string source)
    {
        if (string.IsNullOrWhiteSpace(command) || BodyPreviewLooksBinary(body))
        {
            return body;
        }

        var result = await ExternalHookService.RunResponseHookDetailedAsync(command, new ExternalHookRequest
        {
            Method = session.Method,
            Url = session.Url,
            Host = session.Host,
            StatusCode = session.StatusCode ?? e.HttpClient.Response.StatusCode,
            StatusText = session.StatusText,
            RequestHeaders = session.RequestHeaders,
            RequestBody = session.RequestBody,
            ResponseHeaders = session.ResponseHeaders,
            ResponseBody = body
        });
        LogHookExecution(source, "Response", session.Method, session.Host, session.Url, result);
        var hookResponse = result.Response;

        return hookResponse is null ? body : ApplyResponseHookResponse(e, session, body, hookResponse);
    }

    private static string ApplyResponseHookResponse(SessionEventArgs e, CapturedSession session, string body, ExternalHookResponse hookResponse)
    {
        if (hookResponse.StatusCode is not null)
        {
            e.HttpClient.Response.StatusCode = hookResponse.StatusCode.Value;
            session.StatusCode = hookResponse.StatusCode.Value;
        }

        if (hookResponse.StatusText is not null)
        {
            e.HttpClient.Response.StatusDescription = hookResponse.StatusText;
            session.StatusText = hookResponse.StatusText;
        }

        if (hookResponse.ResponseHeaders is not null)
        {
            e.HttpClient.Response.Headers.Clear();
            foreach (var (name, value) in HarExportService.ParseHeaders(hookResponse.ResponseHeaders))
            {
                if (!IsRestrictedEditableHeader(name))
                {
                    e.HttpClient.Response.Headers.AddHeader(name, value);
                }
            }

            session.ResponseHeaders = hookResponse.ResponseHeaders;
        }

        if (hookResponse.ResponseBody is not null)
        {
            e.SetResponseBodyString(hookResponse.ResponseBody);
            return hookResponse.ResponseBody;
        }

        return body;
    }

    private void LogHookExecution(string source, string stage, string method, string host, string url, HookExecutionResult result)
    {
        if (!result.Success && string.IsNullOrWhiteSpace(result.Error) && result.Response is null)
        {
            return;
        }

        PluginLogCaptured?.Invoke(this, new PluginLogEntry
        {
            Source = source,
            Stage = stage,
            Method = method,
            Host = host,
            Url = url,
            DurationMs = result.DurationMs,
            Success = result.Success,
            Modified = HookModified(result.Response),
            Dropped = result.Response?.Drop == true,
            Message = result.TimedOut ? "Timed out." : TrimLogMessage(result.Error)
        });
    }

    private static bool HookModified(ExternalHookResponse? response)
    {
        return response is not null
            && (response.Drop == true
                || response.StatusCode is not null
                || response.StatusText is not null
                || response.Method is not null
                || response.Url is not null
                || response.RequestHeaders is not null
                || response.RequestBody is not null
                || response.ResponseHeaders is not null
                || response.ResponseBody is not null);
    }

    private static string PluginDisplayName(PluginManifest plugin)
    {
        if (!string.IsNullOrWhiteSpace(plugin.Name))
        {
            return plugin.Name;
        }

        return string.IsNullOrWhiteSpace(plugin.Id) ? "Plugin" : plugin.Id;
    }

    private static string TrimLogMessage(string message)
    {
        if (string.IsNullOrWhiteSpace(message))
        {
            return string.Empty;
        }

        message = message.ReplaceLineEndings(" ").Trim();
        return message.Length <= 240 ? message : message[..240] + "...";
    }

    private static bool RuleApplies(RewriteRule rule, string target, string url, string host, string method, int? statusCode)
    {
        if (!rule.Enabled || !rule.Target.Equals(target, StringComparison.OrdinalIgnoreCase))
        {
            return false;
        }

        if (string.IsNullOrWhiteSpace(rule.Match))
        {
            return true;
        }

        if (statusCode is null)
        {
            return FilterExpressionService.MatchesRequest(url, host, method, rule.Match);
        }

        var session = new CapturedSession(0, DateTimeOffset.Now, method, url, host, url.StartsWith("https://", StringComparison.OrdinalIgnoreCase))
        {
            StatusCode = statusCode
        };
        return FilterExpressionService.Matches(session, rule.Match);
    }

    private bool ShouldIntercept(string url, string host)
    {
        if (!IsInterceptEnabled)
        {
            return false;
        }

        if (_interceptRules.Count == 0)
        {
            return true;
        }

        return _interceptRules.Any(rule => FilterExpressionService.MatchesRequest(url, host, string.Empty, rule));
    }

    private bool ShouldInterceptResponse(CapturedSession session, int statusCode)
    {
        if (!IsResponseInterceptEnabled)
        {
            return false;
        }

        if (_responseInterceptRules.Count == 0)
        {
            return true;
        }

        return _responseInterceptRules.Any(rule => FilterExpressionService.Matches(session, rule));
    }

    private static bool IsRestrictedEditableHeader(string name)
    {
        return name.Equals("content-length", StringComparison.OrdinalIgnoreCase)
            || name.Equals("proxy-connection", StringComparison.OrdinalIgnoreCase)
            || name.Equals("transfer-encoding", StringComparison.OrdinalIgnoreCase);
    }

    private static ProxyServer CreateCertificateOnlyServer()
    {
        var server = new ProxyServer();
        server.CertificateManager.RootCertificateName = "MitmStudio Root CA";
        server.CertificateManager.RootCertificateIssuerName = "MitmStudio";
        return server;
    }

    private void AttachWebSocketCapture(SessionEventArgs e, string url, string host)
    {
        e.DataSent += (_, args) => DecodeWebSocketFrames(e.WebSocketDecoderSend, args.Buffer, args.Offset, args.Count, "Client -> Server", url, host);
        e.DataReceived += (_, args) => DecodeWebSocketFrames(e.WebSocketDecoderReceive, args.Buffer, args.Offset, args.Count, "Server -> Client", url, host);
        StatusChanged?.Invoke(this, $"WebSocket capture attached: {url}");
    }

    private void DecodeWebSocketFrames(WebSocketDecoder decoder, byte[] buffer, int offset, int count, string direction, string url, string host)
    {
        try
        {
            foreach (var frame in decoder.Decode(buffer, offset, count))
            {
                var preview = frame.OpCode.ToString().Equals("Text", StringComparison.OrdinalIgnoreCase)
                    ? frame.GetText()
                    : BodyPreviewService.CreatePreview(frame.Data.ToArray(), string.Empty);
                if (preview.Length > 500)
                {
                    preview = preview[..500] + " [truncated]";
                }

                WebSocketMessageCaptured?.Invoke(this, new WebSocketMessage
                {
                    Direction = direction,
                    Host = host,
                    Url = url,
                    OpCode = frame.OpCode.ToString(),
                    Length = frame.Data.Length,
                    Preview = preview
                });
            }
        }
        catch
        {
            // WebSocket frames can be fragmented across TCP reads; decoder failures should never block traffic.
        }
    }

    private void ApplyUpstreamProxy(ProxyServer? proxyServer)
    {
        if (proxyServer is null)
        {
            return;
        }

        if (!_upstreamProxySettings.Enabled)
        {
            proxyServer.UpStreamHttpProxy = null;
            proxyServer.UpStreamHttpsProxy = null;
            return;
        }

        var upstream = string.IsNullOrEmpty(_upstreamProxySettings.Username)
            ? new ExternalProxy(_upstreamProxySettings.Host, _upstreamProxySettings.Port)
            : new ExternalProxy(_upstreamProxySettings.Host, _upstreamProxySettings.Port, _upstreamProxySettings.Username, _upstreamProxySettings.Password);
        upstream.ProxyType = ExternalProxyType.Http;
        upstream.BypassLocalhost = true;
        proxyServer.UpStreamHttpProxy = upstream;
        proxyServer.UpStreamHttpsProxy = upstream;
    }

    private bool ShouldBypassSsl(string host)
    {
        return _sslPassthroughHosts.Any(rule => HostMatches(rule, host));
    }

    private static bool HostMatches(string rule, string host)
    {
        if (string.Equals(rule, host, StringComparison.OrdinalIgnoreCase))
        {
            return true;
        }

        if (rule.StartsWith("*.") && host.EndsWith(rule[1..], StringComparison.OrdinalIgnoreCase))
        {
            return true;
        }

        return false;
    }

    private void ThrowIfDisposed()
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
    }
}
