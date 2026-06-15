using System.Windows;
using MitmStudio.App.Models;

namespace MitmStudio.App;

public partial class ReplayHistoryWindow : Window
{
    public ReplayHistoryWindow(IEnumerable<ReplayGroupStat> stats)
    {
        InitializeComponent();
        DataContext = stats.ToList();
    }
}
