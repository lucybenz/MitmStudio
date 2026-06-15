using System.ComponentModel;
using System.Runtime.CompilerServices;

namespace MitmStudio.App.Models;

public sealed class CapturedSession : INotifyPropertyChanged
{
    private int? _statusCode;
    private long? _responseBytes;
    private string _statusText = "Pending";
    private string _requestHeaders = string.Empty;
    private string _responseHeaders = string.Empty;
    private string _requestBody = string.Empty;
    private string _responseBody = string.Empty;
    private TimeSpan? _duration;
    private bool _isComplete;
    private bool _isReplay;
    private bool _isPinned;
    private string _note = string.Empty;
    private string _replayGroupId = string.Empty;

    public CapturedSession(long id, DateTimeOffset startedAt, string method, string url, string host, bool isHttps)
    {
        Id = id;
        StartedAt = startedAt;
        Method = method;
        Url = url;
        Host = host;
        IsHttps = isHttps;
    }

    public event PropertyChangedEventHandler? PropertyChanged;

    public long Id { get; }

    public DateTimeOffset StartedAt { get; }

    public string Time => StartedAt.ToLocalTime().ToString("HH:mm:ss.fff");

    public string Method { get; }

    public string Url { get; }

    public string Host { get; }

    public bool IsHttps { get; }

    public string Scheme => IsHttps ? "HTTPS" : "HTTP";

    public int? StatusCode
    {
        get => _statusCode;
        set => SetField(ref _statusCode, value);
    }

    public string StatusText
    {
        get => _statusText;
        set => SetField(ref _statusText, value);
    }

    public long? ResponseBytes
    {
        get => _responseBytes;
        set => SetField(ref _responseBytes, value);
    }

    public TimeSpan? Duration
    {
        get => _duration;
        set
        {
            if (SetField(ref _duration, value))
            {
                OnPropertyChanged(nameof(DurationMs));
            }
        }
    }

    public string DurationMs => Duration is null ? string.Empty : $"{Duration.Value.TotalMilliseconds:N0} ms";

    public string Size => ResponseBytes is null ? string.Empty : FormatBytes(ResponseBytes.Value);

    public bool IsComplete
    {
        get => _isComplete;
        set => SetField(ref _isComplete, value);
    }

    public bool IsReplay
    {
        get => _isReplay;
        set
        {
            if (SetField(ref _isReplay, value))
            {
                OnPropertyChanged(nameof(Source));
            }
        }
    }

    public string Source => IsReplay ? "Replay" : "Live";

    public string ReplayGroupId
    {
        get => _replayGroupId;
        set => SetField(ref _replayGroupId, value);
    }

    public bool IsPinned
    {
        get => _isPinned;
        set
        {
            if (SetField(ref _isPinned, value))
            {
                OnPropertyChanged(nameof(PinText));
            }
        }
    }

    public string PinText => IsPinned ? "*" : string.Empty;

    public string Note
    {
        get => _note;
        set => SetField(ref _note, value);
    }

    public string RequestHeaders
    {
        get => _requestHeaders;
        set => SetField(ref _requestHeaders, value);
    }

    public string ResponseHeaders
    {
        get => _responseHeaders;
        set => SetField(ref _responseHeaders, value);
    }

    public string RequestBody
    {
        get => _requestBody;
        set => SetField(ref _requestBody, value);
    }

    public string ResponseBody
    {
        get => _responseBody;
        set => SetField(ref _responseBody, value);
    }

    private bool SetField<T>(ref T field, T value, [CallerMemberName] string? propertyName = null)
    {
        if (EqualityComparer<T>.Default.Equals(field, value))
        {
            return false;
        }

        field = value;
        OnPropertyChanged(propertyName);
        return true;
    }

    private void OnPropertyChanged([CallerMemberName] string? propertyName = null)
    {
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
    }

    private static string FormatBytes(long bytes)
    {
        string[] units = ["B", "KB", "MB", "GB"];
        var size = (double)bytes;
        var unit = 0;

        while (size >= 1024 && unit < units.Length - 1)
        {
            size /= 1024;
            unit++;
        }

        return unit == 0 ? $"{bytes} B" : $"{size:N1} {units[unit]}";
    }
}
