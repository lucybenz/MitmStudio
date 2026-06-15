using System.ComponentModel;
using System.Runtime.CompilerServices;
using System.Windows;
using MitmStudio.App.Models;

namespace MitmStudio.App;

public partial class InterceptEditorWindow : Window, INotifyPropertyChanged
{
    private string _headers;
    private string _body;

    public InterceptEditorWindow(ReplayRequest request)
    {
        InitializeComponent();
        Summary = $"{request.Method} {request.Url}";
        _headers = request.Headers;
        _body = request.Body;
        DataContext = this;
    }

    public event PropertyChangedEventHandler? PropertyChanged;

    public string Summary { get; }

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

    public InterceptDecision Decision { get; private set; } = new();

    private void ForwardButton_Click(object sender, RoutedEventArgs e)
    {
        Decision = new InterceptDecision
        {
            Drop = false,
            Headers = Headers,
            Body = Body
        };
        DialogResult = true;
    }

    private void DropButton_Click(object sender, RoutedEventArgs e)
    {
        Decision = new InterceptDecision
        {
            Drop = true,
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

