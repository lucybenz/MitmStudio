using System.Windows;
using MitmStudio.App.Models;

namespace MitmStudio.App;

public partial class PluginLogsWindow : Window
{
    public PluginLogsWindow(IEnumerable<PluginLogEntry> entries)
    {
        InitializeComponent();
        DataContext = entries;
    }
}
