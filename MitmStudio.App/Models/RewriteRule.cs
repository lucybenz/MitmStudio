namespace MitmStudio.App.Models;

public sealed class RewriteRule
{
    public bool Enabled { get; set; } = true;

    public string Match { get; set; } = string.Empty;

    public string Target { get; set; } = "Response";

    public string Action { get; set; } = "SetHeader";

    public string Name { get; set; } = string.Empty;

    public string Value { get; set; } = string.Empty;
}
