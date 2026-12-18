using Bridge.Core.AutoFix;
using Bridge.Core.Translation;

namespace Bridge.Core.UniversalFormat;

public sealed record PlatformCompatibilityResult(
    string FeatureType,
    TargetPlatform Target,
    PlatformAdapterStatus Status,
    string AdapterId,
    string Explanation,
    bool ProducesExecutableCode);

public sealed record PlatformProfileAssessment(
    string FeatureType,
    TargetPlatform Target,
    bool MarkedSupported,
    string Evidence);

public sealed record UniversalPackageCompatibilityReport(
    string PackageFileName,
    bool PackageValid,
    IReadOnlyList<string> ValidationErrors,
    IReadOnlyList<PlatformCompatibilityResult> Results,
    IReadOnlyList<string>? AnalysisNotes = null,
    IReadOnlyList<ModAssemblyInspection>? AssemblyInspections = null,
    IReadOnlyList<PlatformProfileAssessment>? ProfileAssessments = null);
