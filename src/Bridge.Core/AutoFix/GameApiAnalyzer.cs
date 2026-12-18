using System.Reflection.Metadata;
using System.Reflection.PortableExecutable;

namespace Bridge.Core.AutoFix;

public sealed record GameApiReference(
    string TypeName,
    string MemberName
);

public sealed record GameApiAnalysisResult(
    string AssemblyName,
    IReadOnlyList<GameApiReference> References
);

public sealed class GameApiAnalyzer
{
    public GameApiAnalysisResult Analyze(string filePath)
    {
        if (!File.Exists(filePath))
            throw new FileNotFoundException("DLL not found.", filePath);

        using var stream = File.OpenRead(filePath);
        using var peReader = new PEReader(stream);

        if (!peReader.HasMetadata)
            throw new InvalidDataException(
                "File does not contain .NET metadata.");

        MetadataReader reader = peReader.GetMetadataReader();

        if (!reader.IsAssembly)
            throw new InvalidDataException(
                "File is not a managed assembly.");

        var assembly = reader.GetAssemblyDefinition();
        string assemblyName = reader.GetString(assembly.Name);

        var references = new List<GameApiReference>();

        foreach (var handle in reader.MemberReferences)
        {
            var member = reader.GetMemberReference(handle);

            string typeName = ResolveTypeName(
                reader, member.Parent);

            string memberName = reader.GetString(member.Name);

            if (typeName != "Unknown")
            {
                references.Add(new GameApiReference(
                    typeName,
                    memberName
                ));
            }
        }

        var distinctReferences = references
            .Distinct()
            .OrderBy(x => x.TypeName)
            .ThenBy(x => x.MemberName)
            .ToList();

        return new GameApiAnalysisResult(
            assemblyName,
            distinctReferences
        );
    }

    private static string ResolveTypeName(
        MetadataReader reader,
        EntityHandle handle)
    {
        if (handle.Kind == HandleKind.TypeReference)
        {
            var type = reader.GetTypeReference(
                (TypeReferenceHandle)handle);

            string ns = reader.GetString(type.Namespace);
            string name = reader.GetString(type.Name);

            return string.IsNullOrEmpty(ns)
                ? name
                : $"{ns}.{name}";
        }

        if (handle.Kind == HandleKind.TypeDefinition)
        {
            var type = reader.GetTypeDefinition(
                (TypeDefinitionHandle)handle);

            string ns = reader.GetString(type.Namespace);
            string name = reader.GetString(type.Name);

            return string.IsNullOrEmpty(ns)
                ? name
                : $"{ns}.{name}";
        }

        return "Unknown";
    }
}
