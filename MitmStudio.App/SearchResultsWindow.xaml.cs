using System.Windows;
using MitmStudio.App.Models;

namespace MitmStudio.App;

public partial class SearchResultsWindow : Window
{
    private readonly IReadOnlyList<CapturedSession> _sessions;

    public SearchResultsWindow(IEnumerable<CapturedSession> sessions, string initialQuery)
    {
        InitializeComponent();
        _sessions = sessions.ToList();
        QueryBox.Text = initialQuery;
        Search();
    }

    private void SearchButton_Click(object sender, RoutedEventArgs e)
    {
        Search();
    }

    private void Search()
    {
        var query = QueryBox.Text.Trim();
        if (string.IsNullOrWhiteSpace(query))
        {
            ResultsGrid.ItemsSource = Array.Empty<SearchHit>();
            return;
        }

        ResultsGrid.ItemsSource = _sessions.SelectMany(session => Hits(session, query)).Take(1000).ToList();
    }

    private static IEnumerable<SearchHit> Hits(CapturedSession session, string query)
    {
        foreach (var (field, value) in Fields(session))
        {
            var index = value.IndexOf(query, StringComparison.OrdinalIgnoreCase);
            if (index < 0)
            {
                continue;
            }

            yield return new SearchHit
            {
                SessionId = session.Id,
                Field = field,
                Host = session.Host,
                Method = session.Method,
                Url = session.Url,
                Preview = Preview(value, index)
            };
        }
    }

    private static IEnumerable<(string Field, string Value)> Fields(CapturedSession session)
    {
        yield return ("URL", session.Url);
        yield return ("Note", session.Note);
        yield return ("Request Headers", session.RequestHeaders);
        yield return ("Request Body", session.RequestBody);
        yield return ("Response Headers", session.ResponseHeaders);
        yield return ("Response Body", session.ResponseBody);
    }

    private static string Preview(string value, int index)
    {
        var start = Math.Max(0, index - 80);
        var length = Math.Min(value.Length - start, 220);
        return value.Substring(start, length).Replace("\r", " ").Replace("\n", " ");
    }
}
