namespace Bridge.Core.Translation;

public sealed class PlatformFeaturePlanner
{
    private readonly PlatformCapabilityRegistry _registry;

    public PlatformFeaturePlanner(
        PlatformCapabilityRegistry registry)
    {
        _registry = registry;
    }

    public PlatformFeaturePlan CreatePlan(
        UniversalFeature feature,
        TargetPlatform target)
    {
        var analyzer = new FeatureSupportAnalyzer(_registry);
        var report = analyzer.Analyze(feature.FeatureType, target);

        return new PlatformFeaturePlan(
            feature.FeatureId,
            feature.Name,
            target,
            report.Supported,
            report.Supported ? "NativeAdapter" : "NoCompatibleAdapter",
            report.Explanation
        );
    }
}
