namespace Bridge.Core.Translation;

public enum PlatformAdapterStatus
{
    Native,
    Fallback,
    DescriptorOnly,
    Unsupported
}

public sealed record PlatformAdapterPlan(
    string FeatureId,
    string FeatureType,
    TargetPlatform Target,
    PlatformAdapterStatus Status,
    string AdapterId,
    string Explanation,
    bool ProducesExecutableCode
);
