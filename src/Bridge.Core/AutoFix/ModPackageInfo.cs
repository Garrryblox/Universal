namespace Bridge.Core.AutoFix;

public sealed record ModAssemblyInspection(
    string FilePath,
    bool IsManagedAssembly,
    string? AssemblyName,
    IReadOnlyList<string> AssemblyReferences,
    IReadOnlyList<string> TechnologyHints,
    string? InspectionNote
);

public sealed record ModPackageInfo(
    string FileName,
    string PackageFormat,
    IReadOnlyList<string> Files,
    IReadOnlyList<string> DetectedTypes,
    IReadOnlyList<ModAssemblyInspection>? AssemblyInspections = null
);
