using System.Text.Json;
using MitmStudio.App.Models;
using Directory = System.IO.Directory;
using File = System.IO.File;
using Path = System.IO.Path;
using SearchOption = System.IO.SearchOption;

namespace MitmStudio.App.Services;

public static class PluginService
{
    private static readonly JsonSerializerOptions Options = new()
    {
        WriteIndented = true,
        PropertyNameCaseInsensitive = true
    };

    public static string PluginRoot
    {
        get
        {
            var path = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "MitmStudio", "plugins");
            Directory.CreateDirectory(path);
            return path;
        }
    }

    public static IReadOnlyList<PluginManifest> LoadPlugins()
    {
        Directory.CreateDirectory(PluginRoot);
        var manifests = new List<PluginManifest>();
        foreach (var file in Directory.EnumerateFiles(PluginRoot, "plugin.json", SearchOption.AllDirectories))
        {
            try
            {
                var manifest = JsonSerializer.Deserialize<PluginManifest>(File.ReadAllText(file), Options);
                if (manifest is null)
                {
                    continue;
                }

                manifest.Directory = Path.GetDirectoryName(file) ?? PluginRoot;
                if (string.IsNullOrWhiteSpace(manifest.Id))
                {
                    manifest.Id = Path.GetFileName(manifest.Directory);
                }

                if (string.IsNullOrWhiteSpace(manifest.Name))
                {
                    manifest.Name = manifest.Id;
                }

                manifests.Add(manifest);
            }
            catch
            {
                // Ignore invalid plugin manifests; the UI can reload after user fixes them.
            }
        }

        return manifests;
    }

    public static void EnsureExamplePlugin()
    {
        EnsureBuiltInPlugins();
    }

    public static void EnsureBuiltInPlugins()
    {
        WriteBuiltInPlugin(
            "request-trace-header",
            new PluginManifest
            {
                Id = "request-trace-header",
                Name = "Request Trace Header",
                Enabled = false,
                RequestHook = ".\\request.ps1"
            },
            """
$flow = [Console]::In.ReadToEnd() | ConvertFrom-Json
$headers = @()
if ($flow.RequestHeaders) {
  $headers += $flow.RequestHeaders
}
$headers += "x-mitmstudio-trace: $([DateTimeOffset]::UtcNow.ToUnixTimeMilliseconds())"
[pscustomobject]@{
  RequestHeaders = ($headers -join "`r`n")
} | ConvertTo-Json -Compress
""",
            null);

        WriteBuiltInPlugin(
            "cors-dev-relaxer",
            new PluginManifest
            {
                Id = "cors-dev-relaxer",
                Name = "CORS Dev Relaxer",
                Enabled = false,
                ResponseHook = ".\\response.ps1"
            },
            null,
            """
$flow = [Console]::In.ReadToEnd() | ConvertFrom-Json
$headers = @()
if ($flow.ResponseHeaders) {
  $headers += $flow.ResponseHeaders
}
$headers += "access-control-allow-origin: *"
$headers += "access-control-allow-methods: GET, POST, PUT, PATCH, DELETE, OPTIONS"
$headers += "access-control-allow-headers: *"
$headers += "x-mitmstudio-plugin: cors-dev-relaxer"
[pscustomobject]@{
  ResponseHeaders = ($headers -join "`r`n")
} | ConvertTo-Json -Compress
""");

        WriteBuiltInPlugin(
            "tracking-host-blocker",
            new PluginManifest
            {
                Id = "tracking-host-blocker",
                Name = "Tracking Host Blocker",
                Enabled = false,
                RequestHook = ".\\request.ps1"
            },
            """
$flow = [Console]::In.ReadToEnd() | ConvertFrom-Json
$blocked = @(
  "google-analytics.com",
  "googletagmanager.com",
  "doubleclick.net",
  "facebook.net",
  "sentry.io"
)
$hostName = [string]$flow.Host
$shouldDrop = $false
foreach ($blockedHost in $blocked) {
  if ($hostName.EndsWith($blockedHost, [StringComparison]::OrdinalIgnoreCase)) {
    $shouldDrop = $true
    break
  }
}
[pscustomobject]@{
  Drop = $shouldDrop
} | ConvertTo-Json -Compress
""",
            null);

        WriteBuiltInPlugin(
            "body-marker",
            new PluginManifest
            {
                Id = "body-marker",
                Name = "HTML Body Marker",
                Enabled = false,
                ResponseHook = ".\\response.ps1"
            },
            null,
            """
$flow = [Console]::In.ReadToEnd() | ConvertFrom-Json
$body = [string]$flow.ResponseBody
if ($body -and $body.Contains("</body>")) {
  $body = $body.Replace("</body>", "<script>console.debug('MitmStudio body-marker');</script></body>")
  [pscustomobject]@{
    ResponseBody = $body
  } | ConvertTo-Json -Compress
}
""");
    }

    private static void WriteBuiltInPlugin(string folderName, PluginManifest manifest, string? requestScript, string? responseScript)
    {
        var directory = Path.Combine(PluginRoot, folderName);
        Directory.CreateDirectory(directory);
        var manifestPath = Path.Combine(directory, "plugin.json");
        if (File.Exists(manifestPath))
        {
            try
            {
                var existing = JsonSerializer.Deserialize<PluginManifest>(File.ReadAllText(manifestPath), Options);
                if (existing is not null)
                {
                    manifest.Enabled = existing.Enabled;
                }
            }
            catch
            {
                // Regenerate malformed built-in plugin manifests below.
            }
        }

        manifest.Directory = string.Empty;
        File.WriteAllText(manifestPath, JsonSerializer.Serialize(manifest, Options));

        if (requestScript is not null)
        {
            File.WriteAllText(Path.Combine(directory, "request.ps1"), requestScript);
        }

        if (responseScript is not null)
        {
            File.WriteAllText(Path.Combine(directory, "response.ps1"), responseScript);
        }
    }

    public static void SavePlugin(PluginManifest plugin)
    {
        if (string.IsNullOrWhiteSpace(plugin.Directory))
        {
            return;
        }

        var manifestPath = Path.Combine(plugin.Directory, "plugin.json");
        File.WriteAllText(manifestPath, JsonSerializer.Serialize(new PluginManifest
        {
            Id = plugin.Id,
            Name = plugin.Name,
            Enabled = plugin.Enabled,
            RequestHook = plugin.RequestHook,
            ResponseHook = plugin.ResponseHook
        }, Options));
    }

    public static string ResolveCommand(PluginManifest plugin, string command)
    {
        if (string.IsNullOrWhiteSpace(command))
        {
            return string.Empty;
        }

        var trimmed = command.Trim();
        if (trimmed.StartsWith(".\\") || trimmed.StartsWith("./"))
        {
            return "& '" + Path.Combine(plugin.Directory, trimmed[2..]).Replace("'", "''") + "'";
        }

        return trimmed;
    }
}
