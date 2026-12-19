using Xunit;
using System.IO.Compression;
using System.Security.Cryptography;
using System.Text.Json;
using Bridge.Core.UniversalFormat;

namespace Bridge.Core.Tests;

public sealed class UniversalPackageTests
{
    [Fact]
    public async Task BuilderCreatesPackageThatValidatorAccepts()
    {
        var directory = CreateTempDirectory();
        try
        {
            var source = Path.Combine(directory, "sample-mod.zip");
            var output = Path.Combine(directory, "sample.uamp");
            CreateSourceZip(source);

            await new UniversalPackageBuilder().BuildFromZipAsync(source, output);
            var errors = await new UniversalPackageValidator().ValidateAsync(output);

            Assert.Empty(errors);
        }
        finally
        {
            Directory.Delete(directory, recursive: true);
        }
    }

    [Fact]
    public async Task ValidatorRejectsPayloadWhoseHashWasChanged()
    {
        var directory = CreateTempDirectory();
        try
        {
            var source = Path.Combine(directory, "sample-mod.zip");
            var output = Path.Combine(directory, "sample.uamp");
            CreateSourceZip(source);
            await new UniversalPackageBuilder().BuildFromZipAsync(source, output);

            var temporary = Path.Combine(directory, "tampered.uamp");
            using (var input = ZipFile.OpenRead(output))
            using (var changed = ZipFile.Open(temporary, ZipArchiveMode.Create))
            {
                foreach (var entry in input.Entries)
                {
                    var target = changed.CreateEntry(entry.FullName);
                    using var sourceStream = entry.Open();
                    using var targetStream = target.Open();

                    if (entry.FullName == "payload/original-mod.zip")
                    {
                        targetStream.WriteByte(0x42);
                    }
                    else
                    {
                        sourceStream.CopyTo(targetStream);
                    }
                }
            }

            var errors = await new UniversalPackageValidator().ValidateAsync(temporary);
            Assert.Contains(errors, error => error.Contains("SHA-256", StringComparison.Ordinal));
        }
        finally
        {
            Directory.Delete(directory, recursive: true);
        }
    }

    [Fact]
    public async Task ValidatorRejectsArchiveWithoutManifest()
    {
        var directory = CreateTempDirectory();
        try
        {
            var package = Path.Combine(directory, "missing-manifest.uamp");
            using (var archive = ZipFile.Open(package, ZipArchiveMode.Create))
                archive.CreateEntry("payload/original-mod.zip");

            var errors = await new UniversalPackageValidator().ValidateAsync(package);
            Assert.Contains(errors, error => error.Contains("manifest.json", StringComparison.Ordinal));
        }
        finally
        {
            Directory.Delete(directory, recursive: true);
        }
    }

    [Fact]
    public async Task ValidatorReportsMissingPackage()
    {
        var errors = await new UniversalPackageValidator().ValidateAsync(
            Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N") + ".uamp"));

        Assert.Contains(errors, error => error.Contains("not found", StringComparison.OrdinalIgnoreCase));
    }


    [Fact]
    public void ImporterInspectsManagedAssembliesWithoutLoadingThem()
    {
        var directory = CreateTempDirectory();
        try
        {
            var source = Path.Combine(directory, "assembly.zip");
            using (var archive = ZipFile.Open(source, ZipArchiveMode.Create))
            {
                var entry = archive.CreateEntry("Bridge.Core.Tests.dll");
                using var target = entry.Open();
                using var assembly = File.OpenRead(typeof(UniversalPackageTests).Assembly.Location);
                assembly.CopyTo(target);
            }

            var result = new Bridge.Core.AutoFix.ModImporter().InspectZip(source);
            var inspection = Assert.Single(result.AssemblyInspections!);

            Assert.True(inspection.IsManagedAssembly);
            Assert.False(string.IsNullOrWhiteSpace(inspection.AssemblyName));
            Assert.NotNull(inspection.AssemblyReferences);
            Assert.Contains("Metadata-only inspection", inspection.InspectionNote);
            Assert.DoesNotContain("Unity runtime", inspection.TechnologyHints);
            Assert.DoesNotContain("BepInEx plugin framework", inspection.TechnologyHints);
            Assert.DoesNotContain("Harmony patching library", inspection.TechnologyHints);
        }
        finally
        {
            Directory.Delete(directory, recursive: true);
        }
    }

    [Fact]
    public async Task CompatibilityAnalysisInspectsAssembliesEmbeddedInUniversalPackage()
    {
        var directory = CreateTempDirectory();
        try
        {
            var source = Path.Combine(directory, "mod-with-assembly.zip");
            var package = Path.Combine(directory, "mod-with-assembly.uamp");
            using (var archive = ZipFile.Open(source, ZipArchiveMode.Create))
            {
                var entry = archive.CreateEntry("Bridge.Core.Tests.dll");
                using var target = entry.Open();
                using var assembly = File.OpenRead(typeof(UniversalPackageTests).Assembly.Location);
                assembly.CopyTo(target);
            }

            await new UniversalPackageBuilder().BuildFromZipAsync(source, package);
            var analyzer = new UniversalPackageCompatibilityAnalyzer(
                UniversalPackageCompatibilityAnalyzer.CreateDescriptorRegistry());
            var report = await analyzer.AnalyzeAsync(package);

            Assert.True(report.PackageValid);
            var inspection = Assert.Single(report.AssemblyInspections!);
            Assert.True(inspection.IsManagedAssembly);
            Assert.False(string.IsNullOrWhiteSpace(inspection.AssemblyName));
            Assert.Contains(report.AnalysisNotes!,
                note => note.Contains("Managed assembly metadata was inspected", StringComparison.Ordinal));
        }
        finally
        {
            Directory.Delete(directory, recursive: true);
        }
    }

    [Fact]
    public void AssemblyTechnologyClassifierRecognizesKnownAssemblyNames()
    {
        var hints = Bridge.Core.AutoFix.AssemblyTechnologyClassifier.Classify(
            new[] { "Assembly-CSharp", "UnityEngine.CoreModule", "BepInEx", "0Harmony" });

        Assert.Contains("Among Us / game assemblies", hints);
        Assert.Contains("Unity runtime", hints);
        Assert.Contains("BepInEx plugin framework", hints);
        Assert.Contains("Harmony patching library", hints);
    }

    [Fact]
    public void AssemblyTechnologyClassifierDoesNotMatchUnrelatedSubstrings()
    {
        var hints = Bridge.Core.AutoFix.AssemblyTechnologyClassifier.Classify(
            new[] { "CommunityToolkit", "MyHarmonyHelpers", "NotBepInEx", "UnityLikeUtilities" });

        Assert.Empty(hints);
    }

    [Fact]
    public async Task ValidatorRejectsMalformedZipArchive()
    {
        var directory = CreateTempDirectory();
        try
        {
            var package = Path.Combine(directory, "malformed.uamp");
            await File.WriteAllTextAsync(package, "not a ZIP archive");

            var errors = await new UniversalPackageValidator().ValidateAsync(package);

            Assert.Contains(errors, error => error.Contains("valid readable ZIP", StringComparison.Ordinal));
        }
        finally
        {
            Directory.Delete(directory, recursive: true);
        }
    }

    [Fact]
    public async Task ValidatorRejectsManifestWithInvalidJson()
    {
        var directory = CreateTempDirectory();
        try
        {
            var package = Path.Combine(directory, "invalid-manifest.uamp");
            using (var archive = ZipFile.Open(package, ZipArchiveMode.Create))
            {
                var manifest = archive.CreateEntry("manifest.json");
                await using var stream = manifest.Open();
                await using var writer = new StreamWriter(stream);
                await writer.WriteAsync("{ invalid json");
            }

            var errors = await new UniversalPackageValidator().ValidateAsync(package);

            Assert.Contains(errors, error => error.Contains("invalid JSON", StringComparison.Ordinal));
        }
        finally
        {
            Directory.Delete(directory, recursive: true);
        }
    }

    [Fact]
    public async Task ValidatorRejectsDuplicateArchivePaths()
    {
        var directory = CreateTempDirectory();
        try
        {
            var package = Path.Combine(directory, "duplicate-paths.uamp");
            using (var archive = ZipFile.Open(package, ZipArchiveMode.Create))
            {
                archive.CreateEntry("duplicate.txt");
                archive.CreateEntry("duplicate.txt");
            }

            var errors = await new UniversalPackageValidator().ValidateAsync(package);

            Assert.Contains(errors, error => error.Contains("duplicate archive paths", StringComparison.Ordinal));
        }
        finally
        {
            Directory.Delete(directory, recursive: true);
        }
    }

    [Fact]
    public async Task ValidatorRejectsOversizedManifest()
    {
        var directory = CreateTempDirectory();
        try
        {
            var package = Path.Combine(directory, "oversized-manifest.uamp");
            using (var archive = ZipFile.Open(package, ZipArchiveMode.Create))
            {
                var manifest = archive.CreateEntry("manifest.json", CompressionLevel.NoCompression);
                await using var stream = manifest.Open();
                var oversized = new byte[1024 * 1024 + 1];
                await stream.WriteAsync(oversized);
            }

            var errors = await new UniversalPackageValidator().ValidateAsync(package);

            Assert.Contains(errors, error => error.Contains("1 MB limit", StringComparison.Ordinal));
        }
        finally
        {
            Directory.Delete(directory, recursive: true);
        }
    }

    [Fact]
    public async Task ValidatorRejectsUnsupportedFormatVersionAndInconsistentMetadata()
    {
        var directory = CreateTempDirectory();
        try
        {
            var package = Path.Combine(directory, "unsupported.uamp");
            using (var archive = ZipFile.Open(package, ZipArchiveMode.Create))
            {
                var manifest = archive.CreateEntry("manifest.json");
                await using (var stream = manifest.Open())
                {
                    await JsonSerializer.SerializeAsync(stream, new UniversalPackageManifest(
                        "OTHER", 99, "package-id", "mod.zip", new string('a', 64),
                        DateTimeOffset.UtcNow, "claimed-converted",
                        new[] { "", "CustomRoles", "customroles" }, Array.Empty<string>()));
                }

                archive.CreateEntry("payload/original-mod.zip");
            }

            var errors = await new UniversalPackageValidator().ValidateAsync(package);

            Assert.Contains(errors, error => error.Contains("Unsupported package format", StringComparison.Ordinal));
            Assert.Contains(errors, error => error.Contains("Unsupported package format version", StringComparison.Ordinal));
            Assert.Contains(errors, error => error.Contains("Package ID must match", StringComparison.Ordinal));
            Assert.Contains(errors, error => error.Contains("Unsupported conversion status", StringComparison.Ordinal));
            Assert.Contains(errors, error => error.Contains("Detected types entries cannot be empty", StringComparison.Ordinal));
            Assert.Contains(errors, error => error.Contains("Detected types list contains duplicates", StringComparison.Ordinal));
        }
        finally
        {
            Directory.Delete(directory, recursive: true);
        }
    }

    [Fact]
    public async Task ValidatorRejectsManifestFilePathTraversalAndDuplicates()
    {
        var directory = CreateTempDirectory();
        try
        {
            var source = Path.Combine(directory, "source.zip");
            var package = Path.Combine(directory, "valid.uamp");
            CreateSourceZip(source);
            await new UniversalPackageBuilder().BuildFromZipAsync(source, package);

            var altered = Path.Combine(directory, "altered.uamp");
            using (var input = ZipFile.OpenRead(package))
            using (var output = ZipFile.Open(altered, ZipArchiveMode.Create))
            {
                foreach (var entry in input.Entries)
                {
                    var target = output.CreateEntry(entry.FullName);
                    await using var targetStream = target.Open();
                    if (entry.FullName == "manifest.json")
                    {
                        await using var entryStream = entry.Open();
                        using var reader = new StreamReader(entryStream);
                        var manifest = JsonSerializer.Deserialize<UniversalPackageManifest>(
                            await reader.ReadToEndAsync())!;
                        var modified = manifest with
                        {
                            Files = new[] { "../outside.txt", "C:\\outside.txt", "dup.txt", "DUP.txt" }
                        };
                        await JsonSerializer.SerializeAsync(targetStream, modified);
                    }
                    else
                    {
                        await using var sourceStream = entry.Open();
                        await sourceStream.CopyToAsync(targetStream);
                    }
                }
            }

            var errors = await new UniversalPackageValidator().ValidateAsync(altered);
            Assert.Contains(errors, error => error.Contains("is unsafe", StringComparison.Ordinal));
            Assert.Contains(errors, error => error.Contains("duplicate paths", StringComparison.Ordinal));
        }
        finally
        {
            Directory.Delete(directory, recursive: true);
        }
    }

    [Fact]
    public async Task ValidatorRejectsUnexpectedArchiveEntries()
    {
        var directory = CreateTempDirectory();
        try
        {
            var source = Path.Combine(directory, "source.zip");
            var package = Path.Combine(directory, "valid.uamp");
            var altered = Path.Combine(directory, "extra-entry.uamp");
            CreateSourceZip(source);
            await new UniversalPackageBuilder().BuildFromZipAsync(source, package);

            using (var input = ZipFile.OpenRead(package))
            using (var output = ZipFile.Open(altered, ZipArchiveMode.Create))
            {
                foreach (var entry in input.Entries)
                {
                    var target = output.CreateEntry(entry.FullName);
                    await using var targetStream = target.Open();
                    await using var sourceStream = entry.Open();
                    await sourceStream.CopyToAsync(targetStream);
                }
                output.CreateEntry("unexpected.txt");
            }

            var errors = await new UniversalPackageValidator().ValidateAsync(altered);
            Assert.Contains(errors, error => error.Contains("unsupported archive entries", StringComparison.Ordinal));
        }
        finally
        {
            Directory.Delete(directory, recursive: true);
        }
    }

    [Fact]
    public async Task ValidatorRejectsManifestMissingRequiredFields()
    {
        var directory = CreateTempDirectory();
        try
        {
            var package = Path.Combine(directory, "missing-fields.uamp");
            using (var archive = ZipFile.Open(package, ZipArchiveMode.Create))
            {
                var manifest = archive.CreateEntry("manifest.json");
                await using (var stream = manifest.Open())
                {
                    await JsonSerializer.SerializeAsync(stream, new
                    {
                        Format = "UAMP",
                        FormatVersion = 1,
                        PackageId = "",
                        OriginalFileName = " ",
                        OriginalSha256 = new string('a', 64),
                        CreatedUtc = DateTimeOffset.UtcNow,
                        ConversionStatus = "",
                        DetectedTypes = (string[]?)null,
                        Files = (string[]?)null
                    });
                }

                archive.CreateEntry("payload/original-mod.zip");
            }

            var errors = await new UniversalPackageValidator().ValidateAsync(package);

            Assert.Contains(errors, error => error.Contains("Package ID is required", StringComparison.Ordinal));
            Assert.Contains(errors, error => error.Contains("Original file name is required", StringComparison.Ordinal));
            Assert.Contains(errors, error => error.Contains("Conversion status is required", StringComparison.Ordinal));
            Assert.Contains(errors, error => error.Contains("Detected types list is required", StringComparison.Ordinal));
            Assert.Contains(errors, error => error.Contains("Files list is required", StringComparison.Ordinal));
        }
        finally
        {
            Directory.Delete(directory, recursive: true);
        }
    }

    private static async Task<string> ReadEntryTextAsync(ZipArchiveEntry entry)
    {
        await using var stream = entry.Open();
        using var reader = new StreamReader(stream);
        return await reader.ReadToEndAsync();
    }

    private static string CreateTempDirectory()
    {
        var path = Path.Combine(Path.GetTempPath(), "UniversalBridgeTests", Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(path);
        return path;
    }

    private static void CreateSourceZip(string path)
    {
        using var archive = ZipFile.Open(path, ZipArchiveMode.Create);
        var entry = archive.CreateEntry("mod-info.txt");
        using var writer = new StreamWriter(entry.Open());
        writer.Write("Universal Bridge test fixture");
    }
}
