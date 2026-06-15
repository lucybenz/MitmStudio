using System.Text.Json;
using MitmStudio.App.Models;
using File = System.IO.File;

namespace MitmStudio.App.Services;

public static class CaptureProjectService
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = true,
        PropertyNameCaseInsensitive = true
    };

    public static async Task SaveAsync(IEnumerable<CapturedSession> sessions, string filePath)
    {
        var project = new CaptureProjectDto
        {
            Version = 1,
            SavedAt = DateTimeOffset.Now,
            Sessions = sessions.OrderBy(session => session.Id).Select(SessionDto.FromSession).ToList()
        };

        await File.WriteAllTextAsync(filePath, JsonSerializer.Serialize(project, JsonOptions));
    }

    public static async Task<IReadOnlyList<CapturedSession>> LoadAsync(string filePath)
    {
        var json = await File.ReadAllTextAsync(filePath);
        var project = JsonSerializer.Deserialize<CaptureProjectDto>(json, JsonOptions)
            ?? throw new InvalidOperationException("Invalid MitmStudio project file.");

        return project.Sessions.Select(dto => dto.ToSession()).ToList();
    }

    private sealed class CaptureProjectDto
    {
        public int Version { get; set; }

        public DateTimeOffset SavedAt { get; set; }

        public List<SessionDto> Sessions { get; set; } = [];
    }

    private sealed class SessionDto
    {
        public long Id { get; set; }

        public DateTimeOffset StartedAt { get; set; }

        public string Method { get; set; } = string.Empty;

        public string Url { get; set; } = string.Empty;

        public string Host { get; set; } = string.Empty;

        public bool IsHttps { get; set; }

        public int? StatusCode { get; set; }

        public string StatusText { get; set; } = string.Empty;

        public long? ResponseBytes { get; set; }

        public double? DurationMilliseconds { get; set; }

        public bool IsComplete { get; set; }

        public bool IsReplay { get; set; }

        public string RequestHeaders { get; set; } = string.Empty;

        public string ResponseHeaders { get; set; } = string.Empty;

        public string RequestBody { get; set; } = string.Empty;

        public string ResponseBody { get; set; } = string.Empty;

        public bool IsPinned { get; set; }

        public string Note { get; set; } = string.Empty;

        public string ReplayGroupId { get; set; } = string.Empty;

        public static SessionDto FromSession(CapturedSession session)
        {
            return new SessionDto
            {
                Id = session.Id,
                StartedAt = session.StartedAt,
                Method = session.Method,
                Url = session.Url,
                Host = session.Host,
                IsHttps = session.IsHttps,
                StatusCode = session.StatusCode,
                StatusText = session.StatusText,
                ResponseBytes = session.ResponseBytes,
                DurationMilliseconds = session.Duration?.TotalMilliseconds,
                IsComplete = session.IsComplete,
                IsReplay = session.IsReplay,
                RequestHeaders = session.RequestHeaders,
                ResponseHeaders = session.ResponseHeaders,
                RequestBody = session.RequestBody,
                ResponseBody = session.ResponseBody,
                IsPinned = session.IsPinned,
                Note = session.Note,
                ReplayGroupId = session.ReplayGroupId
            };
        }

        public CapturedSession ToSession()
        {
            return new CapturedSession(Id, StartedAt, Method, Url, Host, IsHttps)
            {
                StatusCode = StatusCode,
                StatusText = StatusText,
                ResponseBytes = ResponseBytes,
                Duration = DurationMilliseconds is null ? null : TimeSpan.FromMilliseconds(DurationMilliseconds.Value),
                IsComplete = IsComplete,
                IsReplay = IsReplay,
                RequestHeaders = RequestHeaders,
                ResponseHeaders = ResponseHeaders,
                RequestBody = RequestBody,
                ResponseBody = ResponseBody,
                IsPinned = IsPinned,
                Note = Note,
                ReplayGroupId = ReplayGroupId
            };
        }
    }
}
