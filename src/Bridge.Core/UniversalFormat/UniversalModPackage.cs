namespace Bridge.Core.UniversalFormat;

public sealed record UniversalModPackage(
    string ModId,
    string Name,
    string Version,
    string OriginalPlatform,
    IReadOnlyList<string> SupportedTargets,
    IReadOnlyList<string> Features,
    IReadOnlyList<string> Dependencies,
    string PackageFormatVersion
);
