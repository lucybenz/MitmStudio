using System.Windows;
using MitmStudio.App.Models;

namespace MitmStudio.App;

public partial class ReplayEditorWindow : Window
{
    public ReplayEditorWindow(ReplayRequest request)
    {
        InitializeComponent();
        Request = request;
        DataContext = Request;
    }

    public ReplayRequest Request { get; }

    private void SendButton_Click(object sender, RoutedEventArgs e)
    {
        if (string.IsNullOrWhiteSpace(Request.Method))
        {
            MessageBox.Show(this, "Method is required.", "Invalid request", MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }

        if (!Uri.TryCreate(Request.Url, UriKind.Absolute, out var uri) || (uri.Scheme != "http" && uri.Scheme != "https"))
        {
            MessageBox.Show(this, "URL must be an absolute http or https URL.", "Invalid request", MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }

        Request.IsHttps = uri.Scheme == "https";
        DialogResult = true;
    }
}
