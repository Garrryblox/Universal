namespace Bridge.Core.AutoFix;

public sealed record ModFeature(
    string FeatureId,
    string FeatureType,
    string Platform,
    IReadOnlyDictionary<string, string> Properties
);
