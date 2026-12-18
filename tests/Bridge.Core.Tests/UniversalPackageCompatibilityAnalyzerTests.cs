using System.IO.Compression;
using System.Text.Json;
using Bridge.Core.UniversalFormat;
using Xunit;

namespace Bridge.Core.Tests;

public sealed class UniversalPackageCompatibilityAnalyzerTests
{
    [Fact]
    public async Task ReportsAdapterAndSeparateProvisionalProfileAssessment()
    {
        var directory = Path.Combine(Path.GetTempPath(), "UniversalBridgeTests", Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(directory);
        try
        {
            var source = Path.Combine(directory, "source.zip");
            var package = Path.Combine(directory, "sample.uamp");
            using (var zip = ZipFile.Open(source, ZipArchiveMode.Create))
                zip.CreateEntry("placeholder.txt");

            await new UniversalPackageBuilder().BuildFromZipAsync(source, package);
            await RewriteManifestDetectedTypes(package, new[] { "CustomRoles" });

            var analyzer = new UniversalPackageCompatibilityAnalyzer(
                UniversalPackageCompatibilityAnalyzer.CreateDescriptorRegistry());
            var report = await analyzer.AnalyzeAsync(package);

            Assert.True(report.PackageValid);
            Assert.Equal(3, report.Results.Count);
            Assert.All(report.Results.Where(x => x.Target is Bridge.Core.Translation.TargetPlatform.PC or Bridge.Core.Translation.TargetPlatform.Android),
                result =>
                {
                    Assert.Equal(Bridge.Core.Translation.PlatformAdapterStatus.DescriptorOnly, result.Status);
                    Assert.False(result.ProducesExecutableCode);
                });
            Assert.Contains(report.Results, result =>
                result.Target == Bridge.Core.Translation.TargetPlatform.iOS &&
                result.Status == Bridge.Core.Translation.PlatformAdapterStatus.Unsupported);

            Assert.Equal(3, report.ProfileAssessments!.Count);
            var pcProfile = Assert.Single(report.ProfileAssessments,
                item => item.Target == Bridge.Core.Translation.TargetPlatform.PC);
            Assert.True(pcProfile.MarkedSupported);
            Assert.Contains("provisional", pcProfile.Evidence, StringComparison.OrdinalIgnoreCase);

            var iosProfile = Assert.Single(report.ProfileAssessments,
                item => item.Target == Bridge.Core.Translation.TargetPlatform.iOS);
            Assert.False(iosProfile.MarkedSupported);
            Assert.Contains("provisional", iosProfile.Evidence, StringComparison.OrdinalIgnoreCase);

            Assert.Contains(report.AnalysisNotes!, note =>
                note.Contains("Adapter results", StringComparison.OrdinalIgnoreCase));
        }
        finally
        {
            Directory.Delete(directory, recursive: true);
        }
    }

    [Fact]
    public async Task InvalidPackageReturnsValidationErrorsWithoutCompatibilityClaims()
    {
        var analyzer = new UniversalPackageCompatibilityAnalyzer(
            UniversalPackageCompatibilityAnalyzer.CreateDescriptorRegistry());

        var report = await analyzer.AnalyzeAsync(
            Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N") + ".uamp"));

        Assert.False(report.PackageValid);
        Assert.NotEmpty(report.ValidationErrors);
        Assert.Empty(report.Results);
        Assert.Null(report.ProfileAssessments);
    }

    [Fact]
    public async Task DoesNotTreatDetectedFileTypesAsUniversalFeatures()
    {
        var directory = Path.Combine(Path.GetTempPath(), "UniversalBridgeTests", Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(directory);
        try
        {
            var source = Path.Combine(directory, "source.zip");
            var package = Path.Combine(directory, "sample.uamp");
            using (var zip = ZipFile.Open(source, ZipArchiveMode.Create))
                zip.CreateEntry("plugin.dll");

            await new UniversalPackageBuilder().BuildFromZipAsync(source, package);
            var analyzer = new UniversalPackageCompatibilityAnalyzer(
                UniversalPackageCompatibilityAnalyzer.CreateDescriptorRegistry());

            var report = await analyzer.AnalyzeAsync(package);

            Assert.True(report.PackageValid);
            Assert.Empty(report.Results);
            Assert.Empty(report.ProfileAssessments!);
            Assert.Contains(report.AnalysisNotes!, note =>
                note.Contains("file/artifact formats", StringComparison.OrdinalIgnoreCase));
            Assert.Contains(report.AnalysisNotes!, note =>
                note.Contains("file extensions alone", StringComparison.OrdinalIgnoreCase));
        }
        finally
        {
            Directory.Delete(directory, recursive: true);
        }
    }

    [Fact]
    public void CompatibilityReportSerializerWritesEnumNamesAsStrings()
    {
        var report = new UniversalPackageCompatibilityReport(
            "sample.uamp",
            true,
            Array.Empty<string>(),
            new[]
            {
                new PlatformCompatibilityResult(
                    "CustomRoles",
                    Bridge.Core.Translation.TargetPlatform.PC,
                    Bridge.Core.Translation.PlatformAdapterStatus.DescriptorOnly,
                    "pc-feature-descriptor",
                    "Descriptor only.",
                    false)
            });

        var json = UniversalPackageCompatibilityReportSerializer.Serialize(report);

        Assert.Contains("\\"Target\\": \\"PC\\"", json);
        Assert.Contains("\\"Status\\": \\"DescriptorOnly\\"", json);
        Assert.Contains("\\"ProducesExecutableCode\\": false", json);
    }

    private static async Task RewriteManifestDetectedTypes(string packagePath, string[] types)
    {
        var temp = packagePath + ".rewrite";
        using (var input = ZipFile.OpenRead(packagePath))
        using (var output = ZipFile.Open(temp, ZipArchiveMode.Create))
        {
            foreach (var entry in input.Entries)
            {
                var target = output.CreateEntry(entry.FullName, CompressionLevel.NoCompression);
                using var sourceStream = entry.Open();
                using var targetStream = target.Open();

                if (entry.FullName == "manifest.json")
                {
                    var manifest = await JsonSerializer.DeserializeAsync<UniversalPackageManifest>(sourceStream);
                    var updated = manifest! with { DetectedTypes = types };
                    await JsonSerializer.SerializeAsync(targetStream, updated);
                }
                else
                {
                    await sourceStream.CopyToAsync(targetStream);
                }
            }
        }

        File.Move(temp, packagePath, overwrite: true);
    }
}
