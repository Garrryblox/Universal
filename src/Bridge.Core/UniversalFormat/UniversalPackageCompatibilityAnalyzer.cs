using System.IO.Compression;
using System.Text.Json;
using Bridge.Core.Translation;

namespace Bridge.Core.UniversalFormat;

/// <summary>
/// Inspects a validated UAMP manifest and reports adapter coverage for each
/// detected feature and requested target. It does not execute or convert mods.
/// </summary>
public sealed class UniversalPackageCompatibilityAnalyzer
{
    private readonly UniversalPackageValidator _validator;
    private readonly PlatformFeatureAdapterRegistry _adapters;
    private readonly IReadOnlyList<TargetPlatform> _targets;

    public UniversalPackageCompatibilityAnalyzer(
        PlatformFeatureAdapterRegistry adapters,
        IEnumerable<TargetPlatform>? targets = null,
        UniversalPackageValidator? validator = null)
    {
        _adapters = adapters ?? throw new ArgumentNullException(nameof(adapters));
        _targets = (targets ?? Enum.GetValues<TargetPlatform>()).Distinct().ToArray();
        _validator = validator ?? new UniversalPackageValidator();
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

        var results = new List<PlatformCompatibilityResult>();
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
            }
        }

        return new UniversalPackageCompatibilityReport(
            Path.GetFileName(packagePath), true, Array.Empty<string>(), results, notes);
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
