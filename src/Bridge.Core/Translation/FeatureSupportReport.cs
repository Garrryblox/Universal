namespace Bridge.Core.Translation;

public sealed record FeatureSupportReport(
    string FeatureName,
    TargetPlatform TargetPlatform,
    bool Supported,
    string Explanation
);
