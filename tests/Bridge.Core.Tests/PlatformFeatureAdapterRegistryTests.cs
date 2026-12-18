using Bridge.Core.Translation;
using Xunit;

namespace Bridge.Core.Tests;

public sealed class PlatformFeatureAdapterRegistryTests
{
    [Fact]
    public void MissingAdapterProducesExplicitUnsupportedPlan()
    {
        var registry = new PlatformFeatureAdapterRegistry();
        var feature = CreateFeature();

        var plan = registry.CreatePlan(feature, TargetPlatform.iOS);

        Assert.Equal(PlatformAdapterStatus.Unsupported, plan.Status);
        Assert.Equal("none", plan.AdapterId);
        Assert.False(plan.ProducesExecutableCode);
    }

    [Fact]
    public void RegisteredAdapterCreatesDescriptorOnlyPlan()
    {
        var registry = new PlatformFeatureAdapterRegistry();
        var feature = CreateFeature();
        registry.Register(new DescriptorAdapter());

        var plan = registry.CreatePlan(feature, TargetPlatform.Android);

        Assert.Equal(PlatformAdapterStatus.DescriptorOnly, plan.Status);
        Assert.Equal("android-role-descriptor", plan.AdapterId);
        Assert.False(plan.ProducesExecutableCode);
    }

    private static UniversalFeature CreateFeature() =>
        new("feature-1", "CustomRoles", "Test role",
            new Dictionary<string, string>());

    private sealed class DescriptorAdapter : IPlatformFeatureAdapter
    {
        public string AdapterId => "android-role-descriptor";
        public TargetPlatform Target => TargetPlatform.Android;

        public bool CanHandle(UniversalFeature feature) =>
            feature.FeatureType.Equals("CustomRoles", StringComparison.OrdinalIgnoreCase);

        public PlatformAdapterPlan CreatePlan(UniversalFeature feature) =>
            new(
                feature.FeatureId,
                feature.FeatureType,
                Target,
                PlatformAdapterStatus.DescriptorOnly,
                AdapterId,
                "Creates a platform-neutral instruction descriptor only; runtime integration is not implemented.",
                ProducesExecutableCode: false);
    }
}
