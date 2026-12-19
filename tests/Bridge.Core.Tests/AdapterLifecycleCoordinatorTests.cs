using Bridge.Core.Translation;
using Xunit;

namespace Bridge.Core.Tests;

public sealed class AdapterLifecycleCoordinatorTests
{
    [Fact]
    public void LifecycleCanInitializeNegotiateAndStop()
    {
        var lifecycle = new AdapterLifecycleCoordinator();
        Assert.Equal(AdapterLifecycleState.Created, lifecycle.State);

        lifecycle.Initialize();
        Assert.Equal(AdapterLifecycleState.Initialized, lifecycle.State);

        lifecycle.MarkNegotiated();
        Assert.Equal(AdapterLifecycleState.Negotiated, lifecycle.State);

        lifecycle.Stop();
        Assert.Equal(AdapterLifecycleState.Stopped, lifecycle.State);
    }

    [Fact]
    public void LifecycleRejectsNegotiationBeforeInitialization()
    {
        var lifecycle = new AdapterLifecycleCoordinator();

        Assert.Throws<InvalidOperationException>(lifecycle.MarkNegotiated);
    }

    [Fact]
    public void LifecycleRejectsRepeatedInitializationAndStop()
    {
        var lifecycle = new AdapterLifecycleCoordinator();
        lifecycle.Initialize();
        Assert.Throws<InvalidOperationException>(lifecycle.Initialize);

        lifecycle.Stop();
        Assert.Throws<InvalidOperationException>(lifecycle.Stop);
    }

    [Fact]
    public void LifecycleMayStopBeforeNegotiation()
    {
        var lifecycle = new AdapterLifecycleCoordinator();
        lifecycle.Initialize();
        lifecycle.Stop();

        Assert.Equal(AdapterLifecycleState.Stopped, lifecycle.State);
    }
}
