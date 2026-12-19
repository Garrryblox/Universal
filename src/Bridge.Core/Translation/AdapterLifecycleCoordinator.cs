namespace Bridge.Core.Translation;

/// <summary>
/// Tracks the declared lifecycle of an adapter host. It does not initialize
/// platform runtimes or execute game code.
/// </summary>
public sealed class AdapterLifecycleCoordinator
{
    public AdapterLifecycleState State { get; private set; } = AdapterLifecycleState.Created;

    public void Initialize()
    {
        RequireState(AdapterLifecycleState.Created);
        State = AdapterLifecycleState.Initialized;
    }

    public void MarkNegotiated()
    {
        RequireState(AdapterLifecycleState.Initialized);
        State = AdapterLifecycleState.Negotiated;
    }

    public void Stop()
    {
        if (State == AdapterLifecycleState.Stopped)
            throw new InvalidOperationException("Adapter is already stopped.");
        State = AdapterLifecycleState.Stopped;
    }

    private void RequireState(AdapterLifecycleState expected)
    {
        if (State != expected)
            throw new InvalidOperationException(
                $"Lifecycle transition requires {expected}; current state is {State}.");
    }
}
