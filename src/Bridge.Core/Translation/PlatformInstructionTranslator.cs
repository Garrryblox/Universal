namespace Bridge.Core.Translation;

public sealed class PlatformInstructionTranslator : IFeatureTranslator
{
    private readonly HashSet<string> _supportedFeatures;

    public string SourcePlatform { get; }
    public string TargetPlatform { get; }

    public PlatformInstructionTranslator(
        string targetPlatform,
        IEnumerable<string> supportedFeatures)
    {
        SourcePlatform = "Universal";
        TargetPlatform = targetPlatform;
        _supportedFeatures = new HashSet<string>(
            supportedFeatures,
            StringComparer.OrdinalIgnoreCase);
    }

    public bool CanTranslate(UniversalFeature feature)
    {
        return _supportedFeatures.Contains(feature.FeatureType);
    }

    public UniversalFeature Translate(UniversalFeature feature)
    {
        if (!CanTranslate(feature))
            throw new NotSupportedException(
                $"Feature {feature.FeatureType} is not supported.");

        var properties = new Dictionary<string, string>(
            feature.Properties)
        {
            ["bridge.targetPlatform"] = TargetPlatform,
            ["bridge.translationMode"] = "instruction-descriptor",
            ["bridge.executableConversion"] = "not-implemented"
        };

        return feature with { Properties = properties };
    }
}
