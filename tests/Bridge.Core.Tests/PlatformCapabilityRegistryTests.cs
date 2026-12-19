using Bridge.Core.Translation;
using Xunit;

namespace Bridge.Core.Tests;

public sealed class PlatformCapabilityRegistryTests
{
    [Fact]
    public void RegistryStoresAndReturnsPlatformProfile()
    {
        var registry = new PlatformCapabilityRegistry();
        var profile = new PlatformCapabilities(TargetPlatform.PC,
            true, true, false, false, false, "Test-only evidence");

        registry.Register(profile);

        Assert.Same(profile, registry.Get(TargetPlatform.PC));
        Assert.Null(registry.Get(TargetPlatform.Android));
        Assert.True(registry.Supports(TargetPlatform.PC, item => item.SupportsCustomRoles));
    }

    [Fact]
    public void RegistryRejectsDuplicatePlatformProfiles()
    {
        var registry = new PlatformCapabilityRegistry();
        registry.Register(new PlatformCapabilities(TargetPlatform.Android,
            false, false, false, false, false));

        Assert.Throws<InvalidOperationException>(() =>
            registry.Register(new PlatformCapabilities(TargetPlatform.Android,
                true, true, true, true, true)));
    }

    [Fact]
    public void RegistryRejectsNullProfile()
    {
        var registry = new PlatformCapabilityRegistry();
        Assert.Throws<ArgumentNullException>(() => registry.Register(null!));
    }

    [Fact]
    public void SupportsReturnsFalseWhenProfileIsMissing()
    {
        var registry = new PlatformCapabilityRegistry();

        Assert.False(registry.Supports(TargetPlatform.iOS, _ => true));
    }
}
