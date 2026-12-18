using System.IO.Compression;

namespace Bridge.Core.AutoFix;

public sealed class ModImporter
{
    private const int MaxFiles = 5000;
    private const long MaxUncompressedSize = 500L * 1024 * 1024;

    public ModPackageInfo InspectZip(string filePath)
    {
        if (!File.Exists(filePath))
            throw new FileNotFoundException("Mod package not found.");

        var files = new List<string>();
        var detectedTypes = new HashSet<string>(
            StringComparer.OrdinalIgnoreCase);

        using var archive = ZipFile.OpenRead(filePath);

        if (archive.Entries.Count > MaxFiles)
            throw new InvalidDataException("Package contains too many files.");

        long totalSize = 0;

        foreach (var entry in archive.Entries)
        {
            if (string.IsNullOrEmpty(entry.Name))
                continue;

            totalSize += entry.Length;

            if (totalSize > MaxUncompressedSize)
                throw new InvalidDataException(
                    "Package exceeds the size limit.");

            string extension = Path.GetExtension(entry.Name)
                .ToLowerInvariant();

            files.Add(entry.FullName);

            switch (extension)
            {
                case ".dll":
                    detectedTypes.Add("Managed Assembly");
                    break;

                case ".json":
                    detectedTypes.Add("JSON Metadata");
                    break;

                case ".assets":
                    detectedTypes.Add("Unity Asset");
                    break;

                case ".bundle":
                    detectedTypes.Add("Unity Asset Bundle");
                    break;

                case ".cs":
                    detectedTypes.Add("C# Source Code");
                    break;

                case ".xml":
                    detectedTypes.Add("XML Metadata");
                    break;
            }
        }

        return new ModPackageInfo(
            Path.GetFileName(filePath),
            "ZIP",
            files,
            detectedTypes.ToList()
        );
    }
}
