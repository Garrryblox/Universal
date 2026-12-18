namespace Bridge.Core.Translation;

public sealed record PlatformFeaturePlan(
    string FeatureId,
    string FeatureName,
    TargetPlatform Target,
    bool CanTranslate,
    string TranslationMethod,
    string Reason
);
