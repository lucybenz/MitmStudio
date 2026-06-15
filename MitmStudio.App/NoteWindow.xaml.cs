using System.Windows;

namespace MitmStudio.App;

public partial class NoteWindow : Window
{
    public NoteWindow(string note)
    {
        InitializeComponent();
        NoteBox.Text = note;
    }

    public string Note { get; private set; } = string.Empty;

    private void SaveButton_Click(object sender, RoutedEventArgs e)
    {
        Note = NoteBox.Text;
        DialogResult = true;
    }
}
