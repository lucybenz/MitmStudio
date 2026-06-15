using System.ComponentModel;
using System.Runtime.CompilerServices;
using System.Windows;
using MitmStudio.App.Models;

namespace MitmStudio.App;

public partial class ResponseEditorWindow : Window, INotifyPropertyChanged
{
    private int _statusCode;
    private string _statusText;
    private string _headers;
    private string _body;

    public ResponseEditorWindow(CapturedSession session, ResponseEdit edit)
    {
        InitializeComponent();
        Summary = $"{session.Method} {session.Url}";
        _statusCode = edit.StatusCode;
        _statusText = edit.StatusText;
        _headers = edit.Headers;
        _body = edit.Body;
        DataContext = this;
    }

    public event PropertyChangedEventHandler? PropertyChanged;

    public string Summary { get; }

    public int StatusCode
    {
        get => _statusCode;
        set
        {
            _statusCode = value;
            OnPropertyChanged();
        }
    }

    public string StatusText
    {
        get => _statusText;
        set
        {
            _statusText = value;
            OnPropertyChanged();
        }
    }

    public string Headers
    {
        get => _headers;
        set
        {
            _headers = value;
            OnPropertyChanged();
        }
    }

    public string Body
    {
        get => _body;
        set
        {
            _body = value;
            OnPropertyChanged();
        }
    }

    public ResponseEdit Edit { get; private set; } = new();

    private void ForwardButton_Click(object sender, RoutedEventArgs e)
    {
        if (StatusCode is < 100 or > 599)
        {
            MessageBox.Show(this, "Status code must be between 100 and 599.", "Invalid response", MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }

        Edit = new ResponseEdit
        {
            StatusCode = StatusCode,
            StatusText = StatusText,
            Headers = Headers,
            Body = Body
        };
        DialogResult = true;
    }

    private void OnPropertyChanged([CallerMemberName] string? propertyName = null)
    {
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
    }
}

