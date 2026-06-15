using System.Windows;
using MitmStudio.App.Models;

namespace MitmStudio.App;

public partial class WebSocketMessagesWindow : Window
{
    public WebSocketMessagesWindow(IEnumerable<WebSocketMessage> messages)
    {
        InitializeComponent();
        DataContext = messages.ToList();
    }
}
