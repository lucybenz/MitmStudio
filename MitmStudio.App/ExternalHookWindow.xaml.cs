using System.Windows;

namespace MitmStudio.App;

public partial class ExternalHookWindow : Window
{
    public ExternalHookWindow(bool enabled, string command, string title = "External Hook")
    {
        InitializeComponent();
        Title = title;
        EnabledBox.IsChecked = enabled;
        CommandBox.Text = command;
    }

    public bool IsEnabledSelected { get; private set; }

    public string Command { get; private set; } = string.Empty;

    private void ApplyButton_Click(object sender, RoutedEventArgs e)
    {
        IsEnabledSelected = EnabledBox.IsChecked == true;
        Command = CommandBox.Text.Trim();
        DialogResult = true;
    }
}
