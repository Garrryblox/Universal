using System.IO.Compression;
using System.Security.Cryptography;
using System.Text.Json;

namespace Bridge.Core.UniversalFormat;

public sealed class UniversalPackageValidator
{
    private const long MaxManifestBytes = 1024 * 1024;
    private const long MaxPayloadBytes = 500L * 1024 * 1024;

    public async Task<IReadOnlyList<string>> ValidateAsync(string packagePath)
    {
        var errors = new List<string>();

        if (!File.Exists(packagePath))
            return new[] { "Universal package file was not found." };

        try
        {
            using var archive = ZipFile.OpenRead(packagePath);

            var duplicatePaths = archive.Entries
                .GroupBy(entry => entry.FullName, StringComparer.Ordinal)
                .Where(group => group.Count() > 1)
                .Select(group => group.Key)
                .ToArray();
            if (duplicatePaths.Length > 0)
                return new[] { $"Package contains duplicate archive paths: {string.Join(", ", duplicatePaths)}." };

            var manifestEntries = archive.Entries
                .Where(entry => entry.FullName == "manifest.json")
                .ToArray();
            if (manifestEntries.Length != 1)
                return new[] { "Package must contain exactly one manifest.json." };

            var manifestEntry = manifestEntries[0];
            var unexpectedEntries = archive.Entries
                .Where(entry => entry.FullName != "manifest.json" &&
                    entry.FullName != "payload/original-mod.zip")
                .Select(entry => entry.FullName)
                .ToArray();
            if (unexpectedEntries.Length > 0)
                return new[] { $"Package contains unsupported archive entries: {string.Join(", ", unexpectedEntries)}." };

            if (manifestEntry.Length > MaxManifestBytes)
                return new[] { "Package manifest exceeds the 1 MB limit." };

            UniversalPackageManifest? manifest;
            await using (var manifestStream = manifestEntry.Open())
            {
                manifest = await JsonSerializer.DeserializeAsync<UniversalPackageManifest>(
                    manifestStream);
            }

            if (manifest is null)
                return new[] { "Package manifest is empty or invalid." };

            if (manifest.Format != "UAMP")
                errors.Add("Unsupported package format.");
            if (manifest.FormatVersion != 1)
                errors.Add($"Unsupported package format version: {manifest.FormatVersion}.");
            if (string.IsNullOrWhiteSpace(manifest.PackageId))
                errors.Add("Package ID is required.");
            if (string.IsNullOrWhiteSpace(manifest.OriginalFileName))
                errors.Add("Original file name is required.");
            if (string.IsNullOrWhiteSpace(manifest.ConversionStatus))
                errors.Add("Conversion status is required.");
            else if (manifest.ConversionStatus != "wrapped-not-converted")
                errors.Add("Unsupported conversion status; UAMP currently only supports wrapped-not-converted.");
            if (manifest.DetectedTypes is null)
                errors.Add("Detected types list is required.");
            else
            {
                if (manifest.DetectedTypes.Any(string.IsNullOrWhiteSpace))
                    errors.Add("Detected types entries cannot be empty.");
                var normalizedTypes = manifest.DetectedTypes
                    .Where(type => !string.IsNullOrWhiteSpace(type))
                    .Select(type => type.Trim())
                    .ToArray();
                if (normalizedTypes.Distinct(StringComparer.OrdinalIgnoreCase).Count() != normalizedTypes.Length)
                    errors.Add("Detected types list contains duplicates.");
            }
            if (manifest.Files is null)
                errors.Add("Files list is required.");
            else
            {
                var duplicateFiles = manifest.Files
                    .Where(path => !string.IsNullOrWhiteSpace(path))
                    .GroupBy(path => path, StringComparer.OrdinalIgnoreCase)
                    .Where(group => group.Count() > 1)
                    .Select(group => group.Key)
                    .ToArray();
                if (duplicateFiles.Length > 0)
                    errors.Add("Manifest files list contains duplicate paths.");
                foreach (var path in manifest.Files)
                {
                    if (string.IsNullOrWhiteSpace(path))
                        errors.Add("Manifest file path cannot be empty.");
                    else if (Path.IsPathRooted(path) ||
                        path.Replace('\\', '/').StartsWith("/", StringComparison.Ordinal) ||
                        (path.Length >= 2 && char.IsLetter(path[0]) && path[1] == ':') ||
                        path.Replace('\\', '/').Split('/').Any(segment => segment == ".."))
                        errors.Add($"Manifest file path '{path}' is unsafe.");
                }
            }
            var expectedHash = manifest.OriginalSha256 ?? string.Empty;
            if (string.IsNullOrWhiteSpace(expectedHash) ||
                expectedHash.Length != 64 ||
                !expectedHash.All(Uri.IsHexDigit))
                errors.Add("Original SHA-256 must be a 64-character hexadecimal value.");
            else if (!string.Equals(manifest.PackageId, expectedHash[..32],
                StringComparison.OrdinalIgnoreCase))
                errors.Add("Package ID must match the first 32 characters of the payload SHA-256.");

            var payloadEntries = archive.Entries
                .Where(entry => entry.FullName == "payload/original-mod.zip")
                .ToArray();
            if (payloadEntries.Length != 1)
            {
                errors.Add("Package must contain exactly one payload/original-mod.zip.");
                return errors;
            }

            var payload = payloadEntries[0];
            if (payload.Length > MaxPayloadBytes)
            {
                errors.Add("Original mod payload exceeds the 500 MB limit.");
                return errors;
            }

            if (expectedHash.Length == 64 && expectedHash.All(Uri.IsHexDigit))
            {
                await using var payloadStream = payload.Open();
                var actualHash = Convert.ToHexString(
                    await SHA256.HashDataAsync(payloadStream));

                if (!actualHash.Equals(expectedHash,
                    StringComparison.OrdinalIgnoreCase))
                    errors.Add("Original payload SHA-256 does not match the manifest.");
            }
        }
        catch (InvalidDataException)
        {
            errors.Add("Package is not a valid readable ZIP archive.");
        }
        catch (JsonException)
        {
            errors.Add("Package manifest contains invalid JSON.");
        }
        catch (IOException ex)
        {
            errors.Add($"Package could not be read: {ex.Message}");
        }

        return errors;
    }
}
