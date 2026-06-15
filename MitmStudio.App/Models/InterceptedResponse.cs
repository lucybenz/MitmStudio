namespace MitmStudio.App.Models;

public sealed class InterceptedResponse
{
    public InterceptedResponse(CapturedSession session, ResponseEdit edit)
    {
        Session = session;
        Edit = edit;
    }

    public CapturedSession Session { get; }

    public ResponseEdit Edit { get; }

    public TaskCompletionSource<ResponseEdit> Completion { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);
}

