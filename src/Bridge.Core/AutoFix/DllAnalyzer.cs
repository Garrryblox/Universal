using System.Reflection.Metadata;
using System.Reflection.PortableExecutable;

namespace Bridge.Core.AutoFix;

public sealed record AssemblyReferenceInfo(
    string Name,
    string Version,
    string Culture
);

public sealed record DllAnalysisResult(
    string FileName,
    string AssemblyName,
    string AssemblyVersion,
    IReadOnlyList<AssemblyReferenceInfo> References
);

public sealed class DllAnalyzer
{
    public DllAnalysisResult Analyze(string filePath)
    {
        if (!File.Exists(filePath))
            throw new FileNotFoundException("DLL not found.", filePath);

        using var stream = File.OpenRead(filePath);
        using var peReader = new PEReader(stream);

        if (!peReader.HasMetadata)
        {
            throw new InvalidDataException(
                "The file does not contain .NET metadata.");
        }

        MetadataReader reader = peReader.GetMetadataReader();

        if (!reader.IsAssembly)
        {
            throw new InvalidDataException(
                "The file is not a managed .NET assembly.");
        }

        AssemblyDefinition assembly = reader.GetAssemblyDefinition();

        string assemblyName =
            reader.GetString(assembly.Name);

        string assemblyVersion =
            assembly.Version.ToString();

        var references = new List<AssemblyReferenceInfo>();

        foreach (AssemblyReferenceHandle handle
            in reader.AssemblyReferences)
        {
            AssemblyReference reference =
                reader.GetAssemblyReference(handle);

            references.Add(new AssemblyReferenceInfo(
                reader.GetString(reference.Name),
                reference.Version.ToString(),
                reference.Culture.IsNil
                    ? "neutral"
                    : reader.GetString(reference.Culture)
            ));
        }

        return new DllAnalysisResult(
            Path.GetFileName(filePath),
            assemblyName,
            assemblyVersion,
            references
        );
    }
}
