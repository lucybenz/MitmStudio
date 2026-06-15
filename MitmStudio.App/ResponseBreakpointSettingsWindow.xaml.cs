using System.Windows;

namespace MitmStudio.App;

public partial class ResponseBreakpointSettingsWindow : Window
{
    public ResponseBreakpointSettingsWindow(bool enabled, IEnumerable<string> rules)
    {
        InitializeComponent();
        EnabledBox.IsChecked = enabled;
        RulesBox.Text = string.Join(Environment.NewLine, rules);
    }

    public bool IsEnabledSelected { get; private set; }

    public IReadOnlyList<string> Rules { get; private set; } = [];

    private void ApplyButton_Click(object sender, RoutedEventArgs e)
    {
        IsEnabledSelected = EnabledBox.IsChecked == true;
        Rules = RulesBox.Text
            .Split(["\r\n", "\n"], StringSplitOptions.RemoveEmptyEntries)
            .Select(rule => rule.Trim())
            .Where(rule => !string.IsNullOrWhiteSpace(rule))
            .ToArray();

        DialogResult = true;
    }
}

