using System.IO.Compression;
using System.Security.Cryptography;
using System.Text.Json;

namespace Bridge.Core.UniversalFormat;

public sealed record UniversalPackageManifest(
    string Format,
    int FormatVersion,
    string PackageId,
    string OriginalFileName,
    string OriginalSha256,
    DateTimeOffset CreatedUtc,
    string ConversionStatus,
    IReadOnlyList<string> DetectedTypes,
    IReadOnlyList<string> Files
);

public sealed class UniversalPackageBuilder
{
    private const long MaxPackageBytes = 500L * 1024 * 1024;

    public async Task BuildFromZipAsync(string sourcePath, string outputPath)
    {
        if (!File.Exists(sourcePath))
            throw new FileNotFoundException("Source mod ZIP was not found.", sourcePath);

        string sourceFullPath = Path.GetFullPath(sourcePath);
        string outputFullPath = Path.GetFullPath(outputPath);

        if (string.Equals(sourceFullPath, outputFullPath,
            StringComparison.OrdinalIgnoreCase))
            throw new InvalidOperationException("Output must differ from source.");

        var importer = new Bridge.Core.AutoFix.ModImporter();
        var inspection = importer.InspectZip(sourceFullPath);

        var fileInfo = new FileInfo(sourceFullPath);
        if (fileInfo.Length > MaxPackageBytes)
            throw new InvalidDataException("Source ZIP exceeds the 500 MB limit.");

        string hash;
        await using (var input = File.OpenRead(sourceFullPath))
        {
            var digest = await SHA256.HashDataAsync(input);
            hash = Convert.ToHexString(digest);
        }

        var manifest = new UniversalPackageManifest(
            "UAMP",
            1,
            hash[..32].ToLowerInvariant(),
            Path.GetFileName(sourceFullPath),
            hash,
            fileInfo.LastWriteTimeUtc,
            "wrapped-not-converted",
            inspection.DetectedTypes,
            inspection.Files
        );

        string? directory = Path.GetDirectoryName(outputFullPath);
        if (!string.IsNullOrEmpty(directory))
            Directory.CreateDirectory(directory);

        string temporaryPath = outputFullPath + ".tmp";
        try
        {
            if (File.Exists(temporaryPath))
                File.Delete(temporaryPath);

            using (var archive = ZipFile.Open(
                temporaryPath, ZipArchiveMode.Create))
            {
                var manifestEntry = archive.CreateEntry(
                    "manifest.json", CompressionLevel.Optimal);
                manifestEntry.LastWriteTime = new DateTimeOffset(
                    1980, 1, 1, 0, 0, 0, TimeSpan.Zero);

                await using (var stream = manifestEntry.Open())
                {
                    await JsonSerializer.SerializeAsync(stream, manifest,
                        new JsonSerializerOptions { WriteIndented = true });
                }

                var payloadEntry = archive.CreateEntry(
                    "payload/original-mod.zip", CompressionLevel.NoCompression);

                await using (var destination = payloadEntry.Open())
                await using (var source = File.OpenRead(sourceFullPath))
                    await source.CopyToAsync(destination);
            }

            File.Move(temporaryPath, outputFullPath, true);
        }
        catch
        {
            if (File.Exists(temporaryPath))
                File.Delete(temporaryPath);
            throw;
        }
    }
}
