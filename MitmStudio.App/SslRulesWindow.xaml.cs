using System.Windows;

namespace MitmStudio.App;

public partial class SslRulesWindow : Window
{
    public SslRulesWindow(IEnumerable<string> rules)
    {
        InitializeComponent();
        RulesBox.Text = string.Join(Environment.NewLine, rules);
    }

    public IReadOnlyList<string> Rules { get; private set; } = [];

    private void ApplyButton_Click(object sender, RoutedEventArgs e)
    {
        Rules = RulesBox.Text
            .Split(["\r\n", "\n"], StringSplitOptions.RemoveEmptyEntries)
            .Select(rule => rule.Trim())
            .Where(rule => !string.IsNullOrWhiteSpace(rule))
            .ToArray();

        DialogResult = true;
    }
}
