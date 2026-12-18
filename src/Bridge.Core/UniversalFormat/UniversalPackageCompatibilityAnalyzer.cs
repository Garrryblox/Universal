using System.IO.Compression;
using System.Text.Json;
using Bridge.Core.AutoFix;
using Bridge.Core.Translation;

namespace Bridge.Core.UniversalFormat;

/// <summary>
/// Inspects a validated UAMP manifest and embedded mod metadata, then reports
/// adapter coverage and separate provisional profile assessments.
/// It does not execute or convert mods.
/// </summary>
public sealed class UniversalPackageCompatibilityAnalyzer
{
    private readonly UniversalPackageValidator _validator;
    private readonly PlatformFeatureAdapterRegistry _adapters;
    private readonly IReadOnlyList<TargetPlatform> _targets;
    private readonly FeatureSupportAnalyzer _profileAnalyzer;

    public UniversalPackageCompatibilityAnalyzer(
        PlatformFeatureAdapterRegistry adapters,
        IEnumerable<TargetPlatform>? targets = null,
        UniversalPackageValidator? validator = null,
        PlatformCapabilityRegistry? capabilities = null)
    {
        _adapters = adapters ?? throw new ArgumentNullException(nameof(adapters));
        _targets = (targets ?? Enum.GetValues<TargetPlatform>()).Distinct().ToArray();
        _validator = validator ?? new UniversalPackageValidator();
        _profileAnalyzer = new FeatureSupportAnalyzer(
            capabilities ?? DefaultPlatformProfiles.Create());
    }

    public async Task<UniversalPackageCompatibilityReport> AnalyzeAsync(string packagePath)
    {
        var errors = await _validator.ValidateAsync(packagePath);
        if (errors.Count > 0)
        {
            return new UniversalPackageCompatibilityReport(
                Path.GetFileName(packagePath), false, errors,
                Array.Empty<PlatformCompatibilityResult>());
        }

        await using var file = File.OpenRead(packagePath);
        using var archive = new ZipArchive(file, ZipArchiveMode.Read);
        var manifestEntry = archive.GetEntry("manifest.json")
            ?? throw new InvalidDataException("Validated package is missing its manifest.");

        UniversalPackageManifest? manifest;
        await using (var stream = manifestEntry.Open())
        {
            manifest = await JsonSerializer.DeserializeAsync<UniversalPackageManifest>(stream);
        }

        if (manifest is null)
            throw new InvalidDataException("Validated package manifest could not be read.");

        var payloadEntry = archive.GetEntry("payload/original-mod.zip")
            ?? throw new InvalidDataException("Validated package is missing its original mod payload.");

        ModPackageInfo payloadInspection;
        await using (var payloadStream = payloadEntry.Open())
        {
            payloadInspection = new ModImporter().InspectZip(
                payloadStream, manifest.OriginalFileName);
        }

        var results = new List<PlatformCompatibilityResult>();
        var profileAssessments = new List<PlatformProfileAssessment>();
        var notes = new List<string>();
        var supportedFeatureTypes = new HashSet<string>(
            new[] { "CustomRoles", "CustomRpc", "CustomUi", "RuntimeCodeLoading", "HarmonyPatches" },
            StringComparer.OrdinalIgnoreCase);
        var detectedTypes = (manifest.DetectedTypes ?? Array.Empty<string>())
            .Where(type => !string.IsNullOrWhiteSpace(type))
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToArray();
        var featureTypes = detectedTypes.Where(supportedFeatureTypes.Contains).ToArray();
        var artifactTypes = detectedTypes.Except(featureTypes, StringComparer.OrdinalIgnoreCase).ToArray();

        if (artifactTypes.Length > 0)
            notes.Add("Detected entries describe file/artifact formats, not confirmed mod features: " +
                string.Join(", ", artifactTypes) + ". Feature compatibility cannot be inferred from file extensions alone.");
        if (featureTypes.Length == 0)
            notes.Add("No recognized universal feature declarations were found. Results are not evidence of platform compatibility.");

        var assemblyHints = payloadInspection.AssemblyInspections?
            .SelectMany(inspection => inspection.TechnologyHints)
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToArray() ?? Array.Empty<string>();

        if (assemblyHints.Length > 0)
            notes.Add("Assembly dependency evidence found: " + string.Join(", ", assemblyHints) +
                ". These references are heuristic clues only; they do not confirm behavior or platform support.");
        else if (payloadInspection.AssemblyInspections?.Count > 0)
            notes.Add("Managed assembly metadata was inspected, but no recognized game/framework dependency hints were found.");

        if (payloadInspection.AssemblyInspections?.Any(item => !item.IsManagedAssembly) == true)
            notes.Add("One or more DLL entries could not be confirmed as managed .NET assemblies; see assembly inspection details.");

        var index = 0;
        foreach (var featureType in featureTypes)
        {
            var feature = new UniversalFeature(
                $"manifest-feature-{index++}",
                featureType,
                featureType,
                new Dictionary<string, string>());

            foreach (var target in _targets)
            {
                var plan = _adapters.CreatePlan(feature, target);
                results.Add(new PlatformCompatibilityResult(
                    featureType,
                    target,
                    plan.Status,
                    plan.AdapterId,
                    plan.Explanation,
                    plan.ProducesExecutableCode));

                var profile = _profileAnalyzer.Analyze(featureType, target);
                profileAssessments.Add(new PlatformProfileAssessment(
                    featureType,
                    target,
                    profile.Supported,
                    profile.Explanation));
            }
        }

        notes.Add("Adapter results describe implemented bridge adapters. Profile assessments describe provisional capability assumptions; neither alone proves that a mod runs in the target game client.");

        return new UniversalPackageCompatibilityReport(
            Path.GetFileName(packagePath), true, Array.Empty<string>(), results,
            notes, payloadInspection.AssemblyInspections, profileAssessments);
    }

    public static PlatformFeatureAdapterRegistry CreateDescriptorRegistry()
    {
        var registry = new PlatformFeatureAdapterRegistry();
        var featureTypes = new[] { "CustomRoles", "CustomRpc", "CustomUi" };

        registry.Register(new DescriptorOnlyFeatureAdapter(
            "pc-feature-descriptor", TargetPlatform.PC, featureTypes));
        registry.Register(new DescriptorOnlyFeatureAdapter(
            "android-feature-descriptor", TargetPlatform.Android, featureTypes));

        // iOS intentionally has no registered adapter until a verified
        // platform-specific implementation exists.
        return registry;
    }
}
