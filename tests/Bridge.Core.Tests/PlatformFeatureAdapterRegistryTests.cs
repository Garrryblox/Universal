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

    [Theory]
    [InlineData(TargetPlatform.PC)]
    [InlineData(TargetPlatform.Android)]
    public void DescriptorAdapterCreatesNonExecutablePlan(TargetPlatform target)
    {
        var registry = new PlatformFeatureAdapterRegistry();
        var feature = CreateFeature();
        var adapter = new DescriptorOnlyFeatureAdapter(
            $"{target.ToString().ToLowerInvariant()}-role-descriptor",
            target,
            new[] { "CustomRoles", "CustomRpc", "CustomUi" });
        registry.Register(adapter);

        var plan = registry.CreatePlan(feature, target);

        Assert.Equal(PlatformAdapterStatus.DescriptorOnly, plan.Status);
        Assert.Equal(adapter.AdapterId, plan.AdapterId);
        Assert.False(plan.ProducesExecutableCode);
        Assert.Contains("not executable", plan.Explanation);
    }

    [Fact]
    public void RegistryRejectsDescriptorPlanClaimingExecutableCode()
    {
        var registry = new PlatformFeatureAdapterRegistry();
        registry.Register(new InvalidDescriptorAdapter());

        Assert.Throws<InvalidOperationException>(
            () => registry.CreatePlan(CreateFeature(), TargetPlatform.Android));
    }

    private static UniversalFeature CreateFeature() =>
        new("feature-1", "CustomRoles", "Test role",
            new Dictionary<string, string>());

    private sealed class InvalidDescriptorAdapter : IPlatformFeatureAdapter
    {
        public string AdapterId => "invalid-descriptor";
        public TargetPlatform Target => TargetPlatform.Android;
        public bool CanHandle(UniversalFeature feature) => true;

        public PlatformAdapterPlan CreatePlan(UniversalFeature feature) =>
            new(feature.FeatureId, feature.FeatureType, Target,
                PlatformAdapterStatus.DescriptorOnly, AdapterId,
                "Invalid test plan.", ProducesExecutableCode: true);
    }
}
