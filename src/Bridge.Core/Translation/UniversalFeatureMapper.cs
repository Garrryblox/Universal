namespace Bridge.Core.Translation;

public sealed class UniversalFeatureMapper
{
    private static readonly HashSet<string> SupportedFeatures =
        new(StringComparer.OrdinalIgnoreCase)
        {
            "CustomRoles",
            "CustomRpc",
            "CustomUi",
            "RuntimeCodeLoading",
            "HarmonyPatches"
        };

    public UniversalFeature Map(
        string featureName,
        IReadOnlyDictionary<string, string>? properties = null)
    {
        if (string.IsNullOrWhiteSpace(featureName))
            throw new ArgumentException("Feature name cannot be empty.");

        if (!SupportedFeatures.TryGetValue(featureName, out var canonicalName))
            throw new NotSupportedException(
                $"Unknown feature: {featureName}");

        return new UniversalFeature(
            Guid.NewGuid().ToString("N"),
            canonicalName,
            canonicalName,
            properties ?? new Dictionary<string, string>()
        );
    }
}
