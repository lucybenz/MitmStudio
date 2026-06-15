using System.Windows;
using MitmStudio.App.Models;

namespace MitmStudio.App;

public partial class HostStatsWindow : Window
{
    public HostStatsWindow(IEnumerable<HostStat> stats)
    {
        InitializeComponent();
        DataContext = stats.ToList();
    }
}

