using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Runtime.CompilerServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using Microsoft.Win32;
using MitmStudio.App.Models;
using MitmStudio.App.Services;
using File = System.IO.File;

namespace MitmStudio.App;

public partial class MainWindow : Window, INotifyPropertyChanged
{
    private readonly ProxyCaptureService _captureService = new();
    private AppSettings _settings = new();
    private CapturedSession? _selectedSession;

    public MainWindow()
    {
        InitializeComponent();
        SessionsView = CollectionViewSource.GetDefaultView(Sessions);
        SessionsView.Filter = FilterSession;
        SessionsView.SortDescriptions.Add(new SortDescription(nameof(CapturedSession.IsPinned), ListSortDirection.Descending));
        SessionsView.SortDescriptions.Add(new SortDescription(nameof(CapturedSession.Id), ListSortDirection.Descending));
        DataContext = this;

        _captureService.SessionStarted += CaptureService_SessionStarted;
        _captureService.SessionUpdated += CaptureService_SessionUpdated;
        _captureService.RequestIntercepted += CaptureService_RequestIntercepted;
        _captureService.ResponseIntercepted += CaptureService_ResponseIntercepted;
        _captureService.WebSocketMessageCaptured += CaptureService_WebSocketMessageCaptured;
        _captureService.PluginLogCaptured += CaptureService_PluginLogCaptured;
        _captureService.StatusChanged += CaptureService_StatusChanged;
        Sessions.CollectionChanged += (_, _) => UpdateSummary();
        Loaded += MainWindow_Loaded;
    }

    public event PropertyChangedEventHandler? PropertyChanged;

    public ObservableCollection<CapturedSession> Sessions { get; } = new();

    public ObservableCollection<WebSocketMessage> WebSocketMessages { get; } = new();

    public ObservableCollection<PluginLogEntry> PluginLogs { get; } = new();

    public ICollectionView SessionsView { get; }

    public CapturedSession? SelectedSession
    {
        get => _selectedSession;
        set
        {
            if (!ReferenceEquals(_selectedSession, value))
            {
                _selectedSession = value;
                OnPropertyChanged();
            }
        }
    }

    private async void StartStopButton_Click(object sender, RoutedEventArgs e)
    {
        try
        {
            if (_captureService.IsRunning)
            {
                await _captureService.StopAsync();
                StartStopButton.Content = "Start";
                PortBox.IsEnabled = true;
                DecryptSslBox.IsEnabled = true;
                return;
            }

            if (!int.TryParse(PortBox.Text, out var port) || port is < 1 or > 65535)
            {
                MessageBox.Show(this, "Port must be a number between 1 and 65535.", "Invalid port", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            await _captureService.StartAsync(port, DecryptSslBox.IsChecked == true);
            _settings.Port = port;
            _settings.DecryptSsl = DecryptSslBox.IsChecked == true;
            await SaveSettingsQuietly();
            StartStopButton.Content = "Stop";
            PortBox.IsEnabled = false;
            DecryptSslBox.IsEnabled = false;
        }
        catch (Exception ex)
        {
            MessageBox.Show(this, ex.Message, "Proxy error", MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    private void PauseButton_Checked(object sender, RoutedEventArgs e)
    {
        _captureService.IsCapturePaused = true;
        StatusText.Text = "Capture paused. Traffic still passes through the proxy.";
    }

    private void PauseButton_Unchecked(object sender, RoutedEventArgs e)
    {
        _captureService.IsCapturePaused = false;
        StatusText.Text = _captureService.IsRunning ? $"Listening on 127.0.0.1:{_captureService.Port}." : "Ready.";
    }

    private void TrustCaButton_Click(object sender, RoutedEventArgs e)
    {
        var confirm = MessageBox.Show(
            this,
            "This will trust the MitmStudio root certificate on this Windows account or machine. Only do this on a development machine you control.",
            "Trust root certificate",
            MessageBoxButton.OKCancel,
            MessageBoxImage.Warning);

        if (confirm != MessageBoxResult.OK)
        {
            return;
        }

        try
        {
            _captureService.TrustRootCertificate();
        }
        catch (Exception ex)
        {
            MessageBox.Show(this, ex.Message, "Certificate error", MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    private void ClearButton_Click(object sender, RoutedEventArgs e)
    {
        Sessions.Clear();
        SelectedSession = null;
    }

    private async void OpenProjectButton_Click(object sender, RoutedEventArgs e)
    {
        var dialog = new OpenFileDialog
        {
            Title = "Open Capture Project",
            Filter = "MitmStudio Capture (*.mitmstudio)|*.mitmstudio|JSON (*.json)|*.json|All files (*.*)|*.*"
        };

        if (dialog.ShowDialog(this) != true)
        {
            return;
        }

        try
        {
            var sessions = await CaptureProjectService.LoadAsync(dialog.FileName);
            Sessions.Clear();
            foreach (var session in sessions.OrderByDescending(session => session.Id))
            {
                Sessions.Add(session);
            }

            SelectedSession = Sessions.FirstOrDefault();
            SessionsView.Refresh();
            UpdateSummary();
            StatusText.Text = $"Loaded {Sessions.Count} sessions from {dialog.FileName}.";
        }
        catch (Exception ex)
        {
            MessageBox.Show(this, ex.Message, "Open failed", MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    private async void SaveProjectButton_Click(object sender, RoutedEventArgs e)
    {
        if (Sessions.Count == 0)
        {
            MessageBox.Show(this, "There are no sessions to save.", "Save Capture", MessageBoxButton.OK, MessageBoxImage.Information);
            return;
        }

        var dialog = new SaveFileDialog
        {
            Title = "Save Capture Project",
            Filter = "MitmStudio Capture (*.mitmstudio)|*.mitmstudio|JSON (*.json)|*.json",
            FileName = $"mitmstudio-{DateTime.Now:yyyyMMdd-HHmmss}.mitmstudio"
        };

        if (dialog.ShowDialog(this) != true)
        {
            return;
        }

        try
        {
            await CaptureProjectService.SaveAsync(Sessions, dialog.FileName);
            StatusText.Text = $"Saved {Sessions.Count} sessions to {dialog.FileName}.";
        }
        catch (Exception ex)
        {
            MessageBox.Show(this, ex.Message, "Save failed", MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    private async void ExportHarButton_Click(object sender, RoutedEventArgs e)
    {
        if (Sessions.Count == 0)
        {
            MessageBox.Show(this, "There are no sessions to export.", "Export HAR", MessageBoxButton.OK, MessageBoxImage.Information);
            return;
        }

        var dialog = new SaveFileDialog
        {
            Title = "Export HAR",
            Filter = "HTTP Archive (*.har)|*.har|JSON (*.json)|*.json",
            FileName = $"mitmstudio-{DateTime.Now:yyyyMMdd-HHmmss}.har"
        };

        if (dialog.ShowDialog(this) != true)
        {
            return;
        }

        try
        {
            await HarExportService.ExportAsync(Sessions, dialog.FileName);
            StatusText.Text = $"Exported {Sessions.Count} sessions to {dialog.FileName}.";
        }
        catch (Exception ex)
        {
            MessageBox.Show(this, ex.Message, "Export failed", MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    private async void ExportCsvButton_Click(object sender, RoutedEventArgs e)
    {
        var visibleSessions = SessionsView.Cast<CapturedSession>().ToList();
        if (visibleSessions.Count == 0)
        {
            MessageBox.Show(this, "There are no visible sessions to export.", "Export CSV", MessageBoxButton.OK, MessageBoxImage.Information);
            return;
        }

        var dialog = new SaveFileDialog
        {
            Title = "Export Visible Sessions CSV",
            Filter = "CSV (*.csv)|*.csv",
            FileName = $"mitmstudio-visible-{DateTime.Now:yyyyMMdd-HHmmss}.csv"
        };

        if (dialog.ShowDialog(this) != true)
        {
            return;
        }

        try
        {
            await CsvExportService.ExportAsync(visibleSessions, dialog.FileName);
            StatusText.Text = $"Exported {visibleSessions.Count} visible sessions to {dialog.FileName}.";
        }
        catch (Exception ex)
        {
            MessageBox.Show(this, ex.Message, "CSV export failed", MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    private void StatsButton_Click(object sender, RoutedEventArgs e)
    {
        var stats = Sessions
            .GroupBy(session => session.Host, StringComparer.OrdinalIgnoreCase)
            .Select(group => new HostStat
            {
                Host = group.Key,
                Count = group.Count(),
                Errors = group.Count(session => session.StatusCode >= 400),
                Bytes = group.Sum(session => session.ResponseBytes ?? 0),
                AverageDurationMs = group.Where(session => session.Duration is not null)
                    .Select(session => session.Duration!.Value.TotalMilliseconds)
                    .DefaultIfEmpty(0)
                    .Average()
            })
            .OrderByDescending(stat => stat.Count)
            .ThenByDescending(stat => stat.Errors)
            .ToList();

        var window = new HostStatsWindow(stats)
        {
            Owner = this
        };
        window.ShowDialog();
    }

    private void WebSocketsButton_Click(object sender, RoutedEventArgs e)
    {
        var window = new WebSocketMessagesWindow(WebSocketMessages)
        {
            Owner = this
        };
        window.ShowDialog();
    }

    private void FindButton_Click(object sender, RoutedEventArgs e)
    {
        var window = new SearchResultsWindow(Sessions, FilterBox.Text)
        {
            Owner = this
        };
        window.ShowDialog();
    }

    private void ReplayHistoryButton_Click(object sender, RoutedEventArgs e)
    {
        var stats = Sessions
            .Where(session => session.IsReplay)
            .GroupBy(session => string.IsNullOrWhiteSpace(session.ReplayGroupId) ? $"{session.Method} {session.Url}" : session.ReplayGroupId)
            .Select(group => new ReplayGroupStat
            {
                Group = group.Key,
                Count = group.Count(),
                Errors = group.Count(session => session.StatusCode >= 400),
                LastStatus = group.OrderByDescending(session => session.StartedAt).FirstOrDefault()?.StatusCode,
                AverageDurationMs = group.Where(session => session.Duration is not null)
                    .Select(session => session.Duration!.Value.TotalMilliseconds)
                    .DefaultIfEmpty(0)
                    .Average()
            })
            .OrderByDescending(stat => stat.Count)
            .ToList();

        var window = new ReplayHistoryWindow(stats)
        {
            Owner = this
        };
        window.ShowDialog();
    }


    private void CopyUrlMenuItem_Click(object sender, RoutedEventArgs e)
    {
        if (SelectedSession is null)
        {
            return;
        }

        Clipboard.SetText(SelectedSession.Url);
        StatusText.Text = "Copied URL.";
    }

    private void CopyRequestHeadersMenuItem_Click(object sender, RoutedEventArgs e)
    {
        if (SelectedSession is null)
        {
            return;
        }

        Clipboard.SetText(SelectedSession.RequestHeaders);
        StatusText.Text = "Copied request headers.";
    }

    private void CopyResponseHeadersMenuItem_Click(object sender, RoutedEventArgs e)
    {
        if (SelectedSession is null)
        {
            return;
        }

        Clipboard.SetText(SelectedSession.ResponseHeaders);
        StatusText.Text = "Copied response headers.";
    }

    private void CopyCurlButton_Click(object sender, RoutedEventArgs e)
    {
        if (SelectedSession is null)
        {
            MessageBox.Show(this, "Select a session first.", "Copy cURL", MessageBoxButton.OK, MessageBoxImage.Information);
            return;
        }

        Clipboard.SetText(RequestReplayService.ToCurl(SelectedSession));
        StatusText.Text = "Copied cURL command.";
    }

    private void TogglePinMenuItem_Click(object sender, RoutedEventArgs e)
    {
        if (SelectedSession is null)
        {
            return;
        }

        SelectedSession.IsPinned = !SelectedSession.IsPinned;
        SessionsView.Refresh();
        StatusText.Text = SelectedSession.IsPinned ? "Session pinned." : "Session unpinned.";
    }

    private void EditNoteMenuItem_Click(object sender, RoutedEventArgs e)
    {
        if (SelectedSession is null)
        {
            return;
        }

        var dialog = new NoteWindow(SelectedSession.Note)
        {
            Owner = this
        };

        if (dialog.ShowDialog() == true)
        {
            SelectedSession.Note = dialog.Note;
            StatusText.Text = "Session note updated.";
        }
    }

    private void CreateResponseHeaderRuleMenuItem_Click(object sender, RoutedEventArgs e)
    {
        if (SelectedSession is null)
        {
            return;
        }

        _settings.RewriteRules.Add(new RewriteRule
        {
            Enabled = true,
            Match = SelectedSession.Host,
            Target = "Response",
            Action = "SetHeader",
            Name = "x-mitmstudio",
            Value = "1"
        });
        _captureService.SetRewriteRules(_settings.RewriteRules);
        _ = SaveSettingsQuietly();
        StatusText.Text = $"Added response header rewrite rule for {SelectedSession.Host}.";
    }

    private void CreateResponseBodyRuleMenuItem_Click(object sender, RoutedEventArgs e)
    {
        if (SelectedSession is null)
        {
            return;
        }

        _settings.RewriteRules.Add(new RewriteRule
        {
            Enabled = true,
            Match = SelectedSession.Host,
            Target = "Response",
            Action = "ReplaceBodyText",
            Name = "find-text",
            Value = "replace-text"
        });
        _captureService.SetRewriteRules(_settings.RewriteRules);
        _ = SaveSettingsQuietly();
        StatusText.Text = $"Added response body rewrite rule for {SelectedSession.Host}.";
    }

    private async void ReplayButton_Click(object sender, RoutedEventArgs e)
    {
        if (SelectedSession is null)
        {
            MessageBox.Show(this, "Select a session first.", "Replay", MessageBoxButton.OK, MessageBoxImage.Information);
            return;
        }

        try
        {
            StatusText.Text = $"Replaying {SelectedSession.Method} {SelectedSession.Url}";
            var replay = await RequestReplayService.ReplayAsync(SelectedSession);
            Sessions.Insert(0, replay);
            SelectedSession = replay;
            StatusText.Text = $"Replay completed with status {replay.StatusCode}.";
        }
        catch (Exception ex)
        {
            MessageBox.Show(this, ex.Message, "Replay failed", MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    private async void EditReplayButton_Click(object sender, RoutedEventArgs e)
    {
        if (SelectedSession is null)
        {
            MessageBox.Show(this, "Select a session first.", "Edit Replay", MessageBoxButton.OK, MessageBoxImage.Information);
            return;
        }

        var request = ReplayRequest.FromSession(SelectedSession);
        var editor = new ReplayEditorWindow(request)
        {
            Owner = this
        };

        if (editor.ShowDialog() != true)
        {
            return;
        }

        try
        {
            StatusText.Text = $"Replaying edited {request.Method} {request.Url}";
            var replay = await RequestReplayService.ReplayAsync(request, SelectedSession.Id, RequestReplayService.ReplayGroupFor(SelectedSession));
            Sessions.Insert(0, replay);
            SelectedSession = replay;
            StatusText.Text = $"Edited replay completed with status {replay.StatusCode}.";
        }
        catch (Exception ex)
        {
            MessageBox.Show(this, ex.Message, "Edit replay failed", MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    private async void ComposerButton_Click(object sender, RoutedEventArgs e)
    {
        var request = new ReplayRequest
        {
            Method = "GET",
            Url = "https://example.com/",
            Headers = "User-Agent: MitmStudio/0.1"
        };

        var editor = new ReplayEditorWindow(request)
        {
            Owner = this,
            Title = "Request Composer"
        };

        if (editor.ShowDialog() != true)
        {
            return;
        }

        try
        {
            StatusText.Text = $"Sending {request.Method} {request.Url}";
            var replay = await RequestReplayService.ReplayAsync(request, NextSyntheticSessionId(), RequestReplayService.ReplayGroupFor(request));
            Sessions.Insert(0, replay);
            SelectedSession = replay;
            StatusText.Text = $"Composer request completed with status {replay.StatusCode}.";
        }
        catch (Exception ex)
        {
            MessageBox.Show(this, ex.Message, "Composer request failed", MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    private void SslRulesButton_Click(object sender, RoutedEventArgs e)
    {
        var dialog = new SslRulesWindow(_captureService.SslPassthroughHosts)
        {
            Owner = this
        };

        if (dialog.ShowDialog() == true)
        {
            _captureService.SetSslPassthroughHosts(dialog.Rules);
            _settings.SslPassthroughHosts = dialog.Rules.ToList();
            _ = SaveSettingsQuietly();
        }
    }

    private void BreakpointsButton_Click(object sender, RoutedEventArgs e)
    {
        var dialog = new BreakpointSettingsWindow(_captureService.IsInterceptEnabled, _captureService.InterceptRules)
        {
            Owner = this
        };

        if (dialog.ShowDialog() == true)
        {
            _captureService.SetInterceptSettings(dialog.IsEnabledSelected, dialog.Rules);
            _settings.RequestBreakpointsEnabled = dialog.IsEnabledSelected;
            _settings.RequestBreakpointRules = dialog.Rules.ToList();
            _ = SaveSettingsQuietly();
        }
    }

    private void ResponseBreakpointsButton_Click(object sender, RoutedEventArgs e)
    {
        var dialog = new ResponseBreakpointSettingsWindow(_captureService.IsResponseInterceptEnabled, _captureService.ResponseInterceptRules)
        {
            Owner = this
        };

        if (dialog.ShowDialog() == true)
        {
            _captureService.SetResponseInterceptSettings(dialog.IsEnabledSelected, dialog.Rules);
            _settings.ResponseBreakpointsEnabled = dialog.IsEnabledSelected;
            _settings.ResponseBreakpointRules = dialog.Rules.ToList();
            _ = SaveSettingsQuietly();
        }
    }

    private void UpstreamButton_Click(object sender, RoutedEventArgs e)
    {
        var dialog = new UpstreamProxyWindow(new UpstreamProxySettings
        {
            Enabled = _settings.UpstreamProxyEnabled,
            Host = _settings.UpstreamHost,
            Port = _settings.UpstreamPort,
            Username = _settings.UpstreamUsername,
            Password = _settings.UpstreamPassword
        })
        {
            Owner = this
        };

        if (dialog.ShowDialog() == true)
        {
            _settings.UpstreamProxyEnabled = dialog.Settings.Enabled;
            _settings.UpstreamHost = dialog.Settings.Host;
            _settings.UpstreamPort = dialog.Settings.Port;
            _settings.UpstreamUsername = dialog.Settings.Username;
            _settings.UpstreamPassword = dialog.Settings.Password;
            _captureService.SetUpstreamProxy(dialog.Settings);
            _ = SaveSettingsQuietly();
        }
    }

    private void RewriteButton_Click(object sender, RoutedEventArgs e)
    {
        var dialog = new RewriteRulesWindow(_settings.RewriteRules)
        {
            Owner = this
        };

        if (dialog.ShowDialog() == true)
        {
            _settings.RewriteRules = dialog.Rules.ToList();
            _captureService.SetRewriteRules(_settings.RewriteRules);
            _ = SaveSettingsQuietly();
        }
    }

    private void RequestHookButton_Click(object sender, RoutedEventArgs e)
    {
        var dialog = new ExternalHookWindow(_settings.ExternalRequestHookEnabled, _settings.ExternalRequestHookCommand, "External Request Hook")
        {
            Owner = this
        };

        if (dialog.ShowDialog() == true)
        {
            _settings.ExternalRequestHookEnabled = dialog.IsEnabledSelected;
            _settings.ExternalRequestHookCommand = dialog.Command;
            _captureService.SetExternalRequestHook(dialog.IsEnabledSelected, dialog.Command);
            _ = SaveSettingsQuietly();
        }
    }

    private void ResponseHookButton_Click(object sender, RoutedEventArgs e)
    {
        var dialog = new ExternalHookWindow(_settings.ExternalResponseHookEnabled, _settings.ExternalResponseHookCommand, "External Response Hook")
        {
            Owner = this
        };

        if (dialog.ShowDialog() == true)
        {
            _settings.ExternalResponseHookEnabled = dialog.IsEnabledSelected;
            _settings.ExternalResponseHookCommand = dialog.Command;
            _captureService.SetExternalResponseHook(dialog.IsEnabledSelected, dialog.Command);
            _ = SaveSettingsQuietly();
        }
    }

    private void PluginsButton_Click(object sender, RoutedEventArgs e)
    {
        var window = new PluginsWindow
        {
            Owner = this
        };
        window.ShowDialog();
        _captureService.ReloadPlugins();
    }

    private void PluginLogsButton_Click(object sender, RoutedEventArgs e)
    {
        var window = new PluginLogsWindow(PluginLogs)
        {
            Owner = this
        };
        window.ShowDialog();
    }

    private void SystemProxyOnButton_Click(object sender, RoutedEventArgs e)
    {
        try
        {
            _captureService.SetAsSystemProxy();
        }
        catch (Exception ex)
        {
            MessageBox.Show(this, ex.Message, "System proxy", MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    private void SystemProxyOffButton_Click(object sender, RoutedEventArgs e)
    {
        try
        {
            _captureService.RestoreSystemProxy();
        }
        catch (Exception ex)
        {
            MessageBox.Show(this, ex.Message, "System proxy", MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    private async void SaveBodyButton_Click(object sender, RoutedEventArgs e)
    {
        if (SelectedSession is null)
        {
            MessageBox.Show(this, "Select a session first.", "Save Body", MessageBoxButton.OK, MessageBoxImage.Information);
            return;
        }

        var body = !string.IsNullOrEmpty(SelectedSession.ResponseBody)
            ? SelectedSession.ResponseBody
            : SelectedSession.RequestBody;

        if (string.IsNullOrEmpty(body))
        {
            MessageBox.Show(this, "The selected session has no captured body.", "Save Body", MessageBoxButton.OK, MessageBoxImage.Information);
            return;
        }

        var dialog = new SaveFileDialog
        {
            Title = "Save Body",
            Filter = "Text (*.txt)|*.txt|JSON (*.json)|*.json|All files (*.*)|*.*",
            FileName = $"session-{SelectedSession.Id}-body.txt"
        };

        if (dialog.ShowDialog(this) != true)
        {
            return;
        }

        try
        {
            await File.WriteAllTextAsync(dialog.FileName, body);
            StatusText.Text = $"Saved body to {dialog.FileName}.";
        }
        catch (Exception ex)
        {
            MessageBox.Show(this, ex.Message, "Save body failed", MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    private void PrettyJsonButton_Click(object sender, RoutedEventArgs e)
    {
        if (SelectedSession is null)
        {
            MessageBox.Show(this, "Select a session first.", "Pretty JSON", MessageBoxButton.OK, MessageBoxImage.Information);
            return;
        }

        var targetIsResponse = !string.IsNullOrWhiteSpace(SelectedSession.ResponseBody);
        var headers = targetIsResponse ? SelectedSession.ResponseHeaders : SelectedSession.RequestHeaders;
        var body = targetIsResponse ? SelectedSession.ResponseBody : SelectedSession.RequestBody;

        if (!BodyFormatService.LooksLikeJson(headers, body))
        {
            MessageBox.Show(this, "The selected body does not look like JSON.", "Pretty JSON", MessageBoxButton.OK, MessageBoxImage.Information);
            return;
        }

        try
        {
            var pretty = BodyFormatService.PrettyJson(body);
            if (targetIsResponse)
            {
                SelectedSession.ResponseBody = pretty;
            }
            else
            {
                SelectedSession.RequestBody = pretty;
            }

            OnPropertyChanged(nameof(SelectedSession));
            StatusText.Text = "Formatted JSON body.";
        }
        catch (Exception ex)
        {
            MessageBox.Show(this, ex.Message, "Pretty JSON failed", MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    private void FilterBox_TextChanged(object sender, TextChangedEventArgs e)
    {
        SessionsView.Refresh();
        UpdateSummary();
    }

    private void MethodFilterBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        SessionsView?.Refresh();
        UpdateSummary();
    }

    private void StatusFilterBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        SessionsView?.Refresh();
        UpdateSummary();
    }

    private void PinnedOnlyBox_Changed(object sender, RoutedEventArgs e)
    {
        SessionsView?.Refresh();
        UpdateSummary();
    }

    protected override async void OnClosing(CancelEventArgs e)
    {
        if (int.TryParse(PortBox.Text, out var port))
        {
            _settings.Port = port;
        }

        _settings.DecryptSsl = DecryptSslBox.IsChecked == true;
        await SaveSettingsQuietly();
        await _captureService.StopAsync();
        _captureService.Dispose();
        base.OnClosing(e);
    }

    private async void MainWindow_Loaded(object sender, RoutedEventArgs e)
    {
        try
        {
            _settings = await AppSettingsService.LoadAsync();
            PortBox.Text = _settings.Port.ToString();
            DecryptSslBox.IsChecked = _settings.DecryptSsl;
            _captureService.SetSslPassthroughHosts(_settings.SslPassthroughHosts);
            _captureService.SetInterceptSettings(_settings.RequestBreakpointsEnabled, _settings.RequestBreakpointRules);
            _captureService.SetResponseInterceptSettings(_settings.ResponseBreakpointsEnabled, _settings.ResponseBreakpointRules);
            _captureService.SetUpstreamProxy(new UpstreamProxySettings
            {
                Enabled = _settings.UpstreamProxyEnabled,
                Host = _settings.UpstreamHost,
                Port = _settings.UpstreamPort,
                Username = _settings.UpstreamUsername,
                Password = _settings.UpstreamPassword
            });
            _captureService.SetRewriteRules(_settings.RewriteRules);
            _captureService.SetExternalRequestHook(_settings.ExternalRequestHookEnabled, _settings.ExternalRequestHookCommand);
            _captureService.SetExternalResponseHook(_settings.ExternalResponseHookEnabled, _settings.ExternalResponseHookCommand);
            _captureService.ReloadPlugins();
            StatusText.Text = $"Settings loaded from {AppSettingsService.SettingsPath}.";
        }
        catch (Exception ex)
        {
            StatusText.Text = $"Settings load failed: {ex.Message}";
        }
    }

    private void CaptureService_SessionStarted(object? sender, CapturedSession session)
    {
        Dispatcher.Invoke(() =>
        {
            Sessions.Insert(0, session);
            SelectedSession ??= session;
            UpdateSummary();
        });
    }

    private void CaptureService_SessionUpdated(object? sender, CapturedSession session)
    {
        Dispatcher.Invoke(() =>
        {
            SessionsView.Refresh();
            if (ReferenceEquals(SelectedSession, session))
            {
                OnPropertyChanged(nameof(SelectedSession));
            }

            UpdateSummary();
        });
    }

    private void CaptureService_StatusChanged(object? sender, string status)
    {
        Dispatcher.Invoke(() => StatusText.Text = status);
    }

    private void CaptureService_RequestIntercepted(object? sender, InterceptedRequest intercepted)
    {
        Dispatcher.Invoke(() =>
        {
            StatusText.Text = $"Breakpoint paused: {intercepted.Request.Method} {intercepted.Request.Url}";
            var dialog = new InterceptEditorWindow(intercepted.Request)
            {
                Owner = this
            };

            if (dialog.ShowDialog() == true)
            {
                intercepted.Completion.TrySetResult(dialog.Decision);
            }
            else
            {
                intercepted.Completion.TrySetResult(new InterceptDecision
                {
                    Drop = false,
                    Headers = intercepted.Request.Headers,
                    Body = intercepted.Request.Body
                });
            }
        });
    }

    private void CaptureService_ResponseIntercepted(object? sender, InterceptedResponse intercepted)
    {
        Dispatcher.Invoke(() =>
        {
            StatusText.Text = $"Response breakpoint paused: {intercepted.Session.StatusCode} {intercepted.Session.Url}";
            var dialog = new ResponseEditorWindow(intercepted.Session, intercepted.Edit)
            {
                Owner = this
            };

            if (dialog.ShowDialog() == true)
            {
                intercepted.Completion.TrySetResult(dialog.Edit);
            }
            else
            {
                intercepted.Completion.TrySetResult(intercepted.Edit);
            }
        });
    }

    private void CaptureService_WebSocketMessageCaptured(object? sender, WebSocketMessage message)
    {
        Dispatcher.Invoke(() =>
        {
            WebSocketMessages.Insert(0, message);
            UpdateSummary();
        });
    }

    private void CaptureService_PluginLogCaptured(object? sender, PluginLogEntry entry)
    {
        Dispatcher.Invoke(() =>
        {
            PluginLogs.Insert(0, entry);
            while (PluginLogs.Count > 1000)
            {
                PluginLogs.RemoveAt(PluginLogs.Count - 1);
            }

            UpdateSummary();
        });
    }

    private bool FilterSession(object item)
    {
        if (item is not CapturedSession session)
        {
            return false;
        }

        var method = SelectedComboValue(MethodFilterBox);
        if (!string.IsNullOrEmpty(method) && method != "All" && !session.Method.Equals(method, StringComparison.OrdinalIgnoreCase))
        {
            return false;
        }

        var status = SelectedComboValue(StatusFilterBox);
        if (!MatchesStatus(session, status))
        {
            return false;
        }

        if (PinnedOnlyBox.IsChecked == true && !session.IsPinned)
        {
            return false;
        }

        var text = FilterBox.Text?.Trim();
        return FilterExpressionService.Matches(session, text);
    }

    private static bool MatchesStatus(CapturedSession session, string? status)
    {
        return status switch
        {
            null or "" or "All" => true,
            "Pending" => session.StatusCode is null,
            "2xx" => session.StatusCode is >= 200 and <= 299,
            "3xx" => session.StatusCode is >= 300 and <= 399,
            "4xx" => session.StatusCode is >= 400 and <= 499,
            "5xx" => session.StatusCode is >= 500 and <= 599,
            _ => true
        };
    }

    private static string? SelectedComboValue(ComboBox comboBox)
    {
        return (comboBox.SelectedItem as ComboBoxItem)?.Content?.ToString();
    }

    private void UpdateSummary()
    {
        if (CaptureSummaryText is null)
        {
            return;
        }

        var visible = SessionsView?.Cast<object>().Count() ?? Sessions.Count;
        CaptureSummaryText.Text = $"{Sessions.Count} sessions, {visible} visible, {WebSocketMessages.Count} ws messages, {PluginLogs.Count} hook logs";
    }

    private void OnPropertyChanged([CallerMemberName] string? propertyName = null)
    {
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
    }

    private async Task SaveSettingsQuietly()
    {
        try
        {
            await AppSettingsService.SaveAsync(_settings);
        }
        catch (Exception ex)
        {
            StatusText.Text = $"Settings save failed: {ex.Message}";
        }
    }

    private long NextSyntheticSessionId()
    {
        return Sessions.Count == 0 ? 1 : Sessions.Max(session => session.Id) + 1;
    }
}
