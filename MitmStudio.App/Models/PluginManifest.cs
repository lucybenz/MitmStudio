namespace MitmStudio.App.Models;

public sealed class PluginManifest
{
    public string Id { get; set; } = string.Empty;

    public string Name { get; set; } = string.Empty;

    public bool Enabled { get; set; } = true;

    public string RequestHook { get; set; } = string.Empty;

    public string ResponseHook { get; set; } = string.Empty;

    public string Directory { get; set; } = string.Empty;
}
