using System.Windows;
using MitmStudio.App.Models;

namespace MitmStudio.App;

public partial class UpstreamProxyWindow : Window
{
    public UpstreamProxyWindow(UpstreamProxySettings settings)
    {
        InitializeComponent();
        EnabledBox.IsChecked = settings.Enabled;
        HostBox.Text = settings.Host;
        PortBox.Text = settings.Port.ToString();
        UsernameBox.Text = settings.Username;
        PasswordBox.Password = settings.Password;
    }

    public UpstreamProxySettings Settings { get; private set; } = new();

    private void ApplyButton_Click(object sender, RoutedEventArgs e)
    {
        if (!int.TryParse(PortBox.Text, out var port) || port is < 1 or > 65535)
        {
            MessageBox.Show(this, "Port must be between 1 and 65535.", "Invalid upstream proxy", MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }

        if (EnabledBox.IsChecked == true && string.IsNullOrWhiteSpace(HostBox.Text))
        {
            MessageBox.Show(this, "Host is required when upstream proxy is enabled.", "Invalid upstream proxy", MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }

        Settings = new UpstreamProxySettings
        {
            Enabled = EnabledBox.IsChecked == true,
            Host = HostBox.Text.Trim(),
            Port = port,
            Username = UsernameBox.Text.Trim(),
            Password = PasswordBox.Password
        };
        DialogResult = true;
    }
}
