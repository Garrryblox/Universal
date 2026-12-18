namespace Bridge.Core.Translation;

public sealed record UniversalFeature(
    string FeatureId,
    string FeatureType,
    string Name,
    IReadOnlyDictionary<string, string> Properties
);
