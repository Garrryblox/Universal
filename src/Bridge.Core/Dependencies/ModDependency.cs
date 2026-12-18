namespace Bridge.Core.Dependencies;

public sealed record ModDependency(
    string Name,
    string Version,
    string Platform,
    bool Required,
    string? SourceUrl = null
);
