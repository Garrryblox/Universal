namespace Bridge.Core.Dependencies;

public sealed record ModManifest(
    string ModId,
    string Name,
    string Version,
    IReadOnlyList<ModDependency> Dependencies
);
