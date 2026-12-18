namespace Bridge.Core.Dependencies;

public sealed record DependencyReport(
    string ModName,
    IReadOnlyList<ModDependency> Dependencies
);
