namespace Bridge.Core.Translation;

public sealed class FeatureSupportAnalyzer
{
    private readonly PlatformCapabilityRegistry _registry;

    public FeatureSupportAnalyzer(PlatformCapabilityRegistry registry)
    {
        _registry = registry ?? throw new ArgumentNullException(nameof(registry));
    }

    public FeatureSupportReport Analyze(
        string featureName,
        TargetPlatform target)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(featureName);

        var capabilities = _registry.Get(target);

        if (capabilities is null)
        {
            return new FeatureSupportReport(
                featureName,
                target,
                false,
                "Support is unknown because no capability profile is registered."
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

        var status = supported
            ? "Feature is marked as supported in the current profile."
            : "Feature is marked as unsupported in the current profile.";
        var evidence = string.IsNullOrWhiteSpace(capabilities.Evidence)
            ? "No evidence description was supplied."
            : capabilities.Evidence;

        return new FeatureSupportReport(
            featureName,
            target,
            supported,
            $"{status} Evidence: {evidence}"
        );
    }
}
