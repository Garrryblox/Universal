using System.Text.Json;
using Bridge.Core.Translation;
using Xunit;

namespace Bridge.Core.Tests;

/// <summary>
/// Offline reference tests: exercise the neutral feature contract through
/// descriptor-only adapters. These tests do not load or patch the game.
/// </summary>
public sealed class OfflineReferenceAdapterTests
{
    [Theory]
    [InlineData(TargetPlatform.PC)]
    [InlineData(TargetPlatform.Android)]
    [InlineData(TargetPlatform.iOS)]
    public void MockAdapterConsumesFeatureAndReturnsNonExecutableDescriptor(TargetPlatform platform)
    {
        var feature = new UniversalFeature(
            "role-001",
            "CustomRoles",
            "Engineer",
            new Dictionary<string, string>
            {
                ["color"] = "cyan",
                ["ability"] = "repair"
            });
        var registry = new PlatformFeatureAdapterRegistry();
        var adapter = new OfflineMockAdapter(platform);
        registry.Register(adapter);

        var plan = registry.CreatePlan(feature, platform);

        Assert.Equal(feature.FeatureId, plan.FeatureId);
        Assert.Equal(feature.FeatureType, plan.FeatureType);
        Assert.Equal(platform, plan.Target);
        Assert.Equal(PlatformAdapterStatus.DescriptorOnly, plan.Status);
        Assert.Equal(adapter.AdapterId, plan.AdapterId);
        Assert.False(plan.ProducesExecutableCode);
        Assert.Contains("offline mock", plan.Explanation, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void UniversalFeatureContractRoundTripsPropertiesThroughJson()
    {
        var original = new UniversalFeature(
            "rpc-002",
            "CustomRpc",
            "RepairRequest",
            new Dictionary<string, string>
            {
                ["messageId"] = "42",
                ["payloadType"] = "string",
                ["payloadSchema"] = "targetId"
            });
        var serializer = new UniversalFeatureSerializer();

        var json = serializer.Serialize(original);
        var restored = serializer.Deserialize(json);

        Assert.NotNull(restored);
        Assert.Equal(original.FeatureId, restored.FeatureId);
        Assert.Equal(original.FeatureType, restored.FeatureType);
        Assert.Equal(original.Name, restored.Name);
        Assert.Equal(original.Properties, restored.Properties);
    }

    private sealed class OfflineMockAdapter(TargetPlatform target) : IPlatformFeatureAdapter
    {
        public string AdapterId => $"offline-mock-{target.ToString().ToLowerInvariant()}";
        public TargetPlatform Target => target;

        public bool CanHandle(UniversalFeature feature) =>
            feature.FeatureType is "CustomRoles" or "CustomRpc" or "CustomUi";

        public PlatformAdapterPlan CreatePlan(UniversalFeature feature)
        {
            if (!CanHandle(feature))
                throw new ArgumentException("Unsupported feature contract.", nameof(feature));

            return new PlatformAdapterPlan(
                feature.FeatureId,
                feature.FeatureType,
                Target,
                PlatformAdapterStatus.DescriptorOnly,
                AdapterId,
                $"Offline mock adapter consumed '{feature.Name}' for {Target}; no game runtime is involved.",
                ProducesExecutableCode: false);
        }
    }
}
