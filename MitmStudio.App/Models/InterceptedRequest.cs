namespace MitmStudio.App.Models;

public sealed class InterceptedRequest
{
    public InterceptedRequest(ReplayRequest request)
    {
        Request = request;
    }

    public ReplayRequest Request { get; }

    public TaskCompletionSource<InterceptDecision> Completion { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);
}

