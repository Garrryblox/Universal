using System.IO.Compression;
using System.Reflection.Metadata;
using System.Reflection.PortableExecutable;

namespace Bridge.Core.AutoFix;

public sealed class ModImporter
{
    private const int MaxFiles = 5000;
    private const long MaxUncompressedSize = 500L * 1024 * 1024;
    private const int MaxAssemblyBytes = 100 * 1024 * 1024;

    public ModPackageInfo InspectZip(string filePath)
    {
        if (!File.Exists(filePath))
            throw new FileNotFoundException("Mod package not found.");

        using var input = File.OpenRead(filePath);
        return InspectZip(input, Path.GetFileName(filePath));
    }

    public ModPackageInfo InspectZip(Stream input, string fileName)
    {
        ArgumentNullException.ThrowIfNull(input);
        if (!input.CanRead)
            throw new ArgumentException("Input stream must be readable.", nameof(input));

        var files = new List<string>();
        var detectedTypes = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var assemblyInspections = new List<ModAssemblyInspection>();

        using var archive = new ZipArchive(input, ZipArchiveMode.Read, leaveOpen: true);
        if (archive.Entries.Count > MaxFiles)
            throw new InvalidDataException("Package contains too many files.");

        long totalSize = 0;
        foreach (var entry in archive.Entries)
        {
            if (string.IsNullOrEmpty(entry.Name))
                continue;

            totalSize += entry.Length;
            if (totalSize > MaxUncompressedSize)
                throw new InvalidDataException("Package exceeds the size limit.");

            string extension = Path.GetExtension(entry.Name).ToLowerInvariant();
            files.Add(entry.FullName);

            switch (extension)
            {
                case ".dll":
                    detectedTypes.Add("Managed Assembly");
                    assemblyInspections.Add(InspectAssembly(entry));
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
            Path.GetFileName(fileName),
            "ZIP",
            files,
            detectedTypes.ToList(),
            assemblyInspections);
    }

    private static ModAssemblyInspection InspectAssembly(ZipArchiveEntry entry)
    {
        if (entry.Length > MaxAssemblyBytes)
        {
            return new ModAssemblyInspection(entry.FullName, false, null,
                Array.Empty<string>(), Array.Empty<string>(),
                "Skipped: assembly exceeds the 100 MB inspection limit.");
        }

        try
        {
            using var input = entry.Open();
            using var buffer = new MemoryStream();
            input.CopyTo(buffer);
            buffer.Position = 0;

            using var peReader = new PEReader(buffer);
            if (!peReader.HasMetadata)
            {
                return new ModAssemblyInspection(entry.FullName, false, null,
                    Array.Empty<string>(), Array.Empty<string>(),
                    "No .NET metadata found; this may be a native or non-managed DLL.");
            }

            var reader = peReader.GetMetadataReader();
            if (!reader.IsAssembly)
            {
                return new ModAssemblyInspection(entry.FullName, false, null,
                    Array.Empty<string>(), Array.Empty<string>(),
                    "Metadata is present, but the file is not a .NET assembly.");
            }

            var definition = reader.GetAssemblyDefinition();
            var name = reader.GetString(definition.Name);
            var references = reader.AssemblyReferences
                .Select(handle => reader.GetString(reader.GetAssemblyReference(handle).Name))
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .OrderBy(value => value, StringComparer.OrdinalIgnoreCase)
                .ToArray();

            var evidenceNames = references.Append(name).ToArray();
            var hints = new List<string>();
            AddHint(hints, evidenceNames, "Among Us / game assemblies", "Assembly-CSharp", "AmongUs");
            AddHint(hints, evidenceNames, "Unity runtime", "UnityEngine", "Unity");
            AddHint(hints, evidenceNames, "BepInEx plugin framework", "BepInEx");
            AddHint(hints, evidenceNames, "Harmony patching library", "0Harmony", "Harmony");

            return new ModAssemblyInspection(entry.FullName, true, name,
                references, hints,
                "Metadata-only inspection. Dependency references are evidence, not proof of mod features or runtime compatibility.");
        }
        catch (BadImageFormatException)
        {
            return new ModAssemblyInspection(entry.FullName, false, null,
                Array.Empty<string>(), Array.Empty<string>(),
                "The DLL is not a readable managed PE assembly.");
        }
        catch (InvalidDataException)
        {
            return new ModAssemblyInspection(entry.FullName, false, null,
                Array.Empty<string>(), Array.Empty<string>(),
                "The archive entry could not be read as an assembly.");
        }
    }

    private static void AddHint(
        ICollection<string> hints, IEnumerable<string> evidenceNames, string label, params string[] tokens)
    {
        // Assembly names are compared as names, not as arbitrary substrings.
        // This avoids false positives such as "CommunityToolkit" matching "Unity".
        if (evidenceNames.Any(name => tokens.Any(token =>
                name.Equals(token, StringComparison.OrdinalIgnoreCase) ||
                name.StartsWith(token + ".", StringComparison.OrdinalIgnoreCase))))
        {
            hints.Add(label);
        }
    }
}