using System.Collections.ObjectModel;
using System.Windows;
using MitmStudio.App.Models;

namespace MitmStudio.App;

public partial class RewriteRulesWindow : Window
{
    public static IReadOnlyList<string> TargetOptions { get; } = ["Request", "Response"];

    public static IReadOnlyList<string> ActionOptions { get; } = ["SetHeader", "RemoveHeader", "ReplaceBodyText", "SetStatusCode", "ReplaceUrlText", "MapLocalFile"];

    private readonly ObservableCollection<RewriteRule> _rules;

    public RewriteRulesWindow(IEnumerable<RewriteRule> rules)
    {
        InitializeComponent();
        _rules = new ObservableCollection<RewriteRule>(rules.Select(Clone));
        DataContext = _rules;
    }

    public IReadOnlyList<RewriteRule> Rules { get; private set; } = [];

    private void AddButton_Click(object sender, RoutedEventArgs e)
    {
        _rules.Add(new RewriteRule
        {
            Enabled = true,
            Match = string.Empty,
            Target = "Response",
            Action = "SetHeader",
            Name = "x-mitmstudio",
            Value = "1"
        });
    }

    private void RemoveButton_Click(object sender, RoutedEventArgs e)
    {
        if (RulesGrid.SelectedItem is RewriteRule rule)
        {
            _rules.Remove(rule);
        }
    }

    private void ApplyButton_Click(object sender, RoutedEventArgs e)
    {
        Rules = _rules.Select(Clone).ToList();
        DialogResult = true;
    }

    private static RewriteRule Clone(RewriteRule rule)
    {
        return new RewriteRule
        {
            Enabled = rule.Enabled,
            Match = rule.Match,
            Target = rule.Target,
            Action = rule.Action,
            Name = rule.Name,
            Value = rule.Value
        };
    }
}
