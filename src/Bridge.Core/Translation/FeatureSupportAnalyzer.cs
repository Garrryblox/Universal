namespace Bridge.Core.Translation;

public sealed class FeatureSupportAnalyzer
{
    private readonly PlatformCapabilityRegistry _registry;

    public FeatureSupportAnalyzer(PlatformCapabilityRegistry registry)
    {
        _registry = registry;
    }

    public FeatureSupportReport Analyze(
        string featureName,
        TargetPlatform target)
    {
        var capabilities = _registry.Get(target);

        if (capabilities is null)
        {
            return new FeatureSupportReport(
                featureName,
                target,
                false,
                "No capability profile registered."
            );
        }

        var supported = featureName switch
        {
            "CustomRoles" => capabilities.SupportsCustomRoles,
            "CustomRpc" => capabilities.SupportsCustomRpc,
            "CustomUi" => capabilities.SupportsCustomUi,
            "RuntimeCodeLoading" => capabilities.SupportsRuntimeCodeLoading,
            "HarmonyPatches" => capabilities.SupportsHarmonyPatches,
            _ => false
        };

        return new FeatureSupportReport(
            featureName,
            target,
            supported,
            supported
                ? "Feature is marked as supported in the current profile."
                : "Feature is marked as unsupported in the current profile."
        );
    }
}
