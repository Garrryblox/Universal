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
