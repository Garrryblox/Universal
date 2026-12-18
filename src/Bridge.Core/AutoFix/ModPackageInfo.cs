namespace Bridge.Core.AutoFix;

public sealed record ModPackageInfo(
    string FileName,
    string PackageFormat,
    IReadOnlyList<string> Files,
    IReadOnlyList<string> DetectedTypes
);
