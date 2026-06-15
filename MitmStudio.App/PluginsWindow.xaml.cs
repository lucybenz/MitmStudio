using System.Collections.ObjectModel;
using System.Diagnostics;
using System.Windows;
using MitmStudio.App.Models;
using MitmStudio.App.Services;

namespace MitmStudio.App;

public partial class PluginsWindow : Window
{
    private ObservableCollection<PluginManifest> _plugins = [];

    public PluginsWindow()
    {
        InitializeComponent();
        PathText.Text = PluginService.PluginRoot;
        Reload();
    }

    public IReadOnlyList<PluginManifest> Plugins => _plugins.ToList();

    private void ReloadButton_Click(object sender, RoutedEventArgs e)
    {
        Reload();
    }

    private void OpenFolderButton_Click(object sender, RoutedEventArgs e)
    {
        Process.Start(new ProcessStartInfo
        {
            FileName = PluginService.PluginRoot,
            UseShellExecute = true
        });
    }

    private void SaveButton_Click(object sender, RoutedEventArgs e)
    {
        foreach (var plugin in _plugins)
        {
            PluginService.SavePlugin(plugin);
        }

        Reload();
    }

    private async void TestButton_Click(object sender, RoutedEventArgs e)
    {
        if (PluginsGrid.SelectedItem is not PluginManifest plugin)
        {
            MessageBox.Show(this, "Select a plugin first.", "Plugin Test", MessageBoxButton.OK, MessageBoxImage.Information);
            return;
        }

        PluginService.SavePlugin(plugin);
        var sample = new ExternalHookRequest
        {
            Method = "GET",
            Url = "https://api.example.com/users?debug=1",
            Host = "api.example.com",
            StatusCode = 200,
            StatusText = "OK",
            RequestHeaders = "user-agent: MitmStudio Test\r\naccept: application/json",
            RequestBody = string.Empty,
            ResponseHeaders = "content-type: text/html; charset=utf-8",
            ResponseBody = "<html><body>MitmStudio plugin test</body></html>"
        };

        var messages = new List<string>();
        if (!string.IsNullOrWhiteSpace(plugin.RequestHook))
        {
            var command = PluginService.ResolveCommand(plugin, plugin.RequestHook);
            var result = await ExternalHookService.RunRequestHookDetailedAsync(command, sample);
            messages.Add(FormatResult("Request", result));
        }

        if (!string.IsNullOrWhiteSpace(plugin.ResponseHook))
        {
            var command = PluginService.ResolveCommand(plugin, plugin.ResponseHook);
            var result = await ExternalHookService.RunResponseHookDetailedAsync(command, sample);
            messages.Add(FormatResult("Response", result));
        }

        if (messages.Count == 0)
        {
            messages.Add("No hook configured.");
        }

        MessageBox.Show(this, string.Join("\r\n\r\n", messages), $"Plugin Test: {plugin.Name}", MessageBoxButton.OK, MessageBoxImage.Information);
    }

    private void Reload()
    {
        PluginService.EnsureBuiltInPlugins();
        _plugins = new ObservableCollection<PluginManifest>(PluginService.LoadPlugins());
        PluginsGrid.ItemsSource = _plugins;
    }

    private static string FormatResult(string stage, HookExecutionResult result)
    {
        if (!result.Success)
        {
            return $"{stage}: failed in {result.DurationMs} ms\r\n{result.Error}";
        }

        if (result.Response is null)
        {
            return $"{stage}: success in {result.DurationMs} ms\r\nNo changes returned.";
        }

        var changes = new List<string>();
        if (result.Response.Drop == true)
        {
            changes.Add("Drop=true");
        }
        if (!string.IsNullOrWhiteSpace(result.Response.Method))
        {
            changes.Add($"Method={result.Response.Method}");
        }
        if (!string.IsNullOrWhiteSpace(result.Response.Url))
        {
            changes.Add($"Url={result.Response.Url}");
        }
        if (result.Response.StatusCode is not null)
        {
            changes.Add($"StatusCode={result.Response.StatusCode}");
        }
        if (result.Response.RequestHeaders is not null)
        {
            changes.Add("RequestHeaders updated");
        }
        if (result.Response.RequestBody is not null)
        {
            changes.Add("RequestBody updated");
        }
        if (result.Response.ResponseHeaders is not null)
        {
            changes.Add("ResponseHeaders updated");
        }
        if (result.Response.ResponseBody is not null)
        {
            changes.Add("ResponseBody updated");
        }

        return $"{stage}: success in {result.DurationMs} ms\r\n{(changes.Count == 0 ? "No changes returned." : string.Join(", ", changes))}";
    }
}
