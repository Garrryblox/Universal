using System.Text.Json;

namespace Bridge.Core.Dependencies;

public sealed class DependencyAnalyzer
{
    private static readonly JsonSerializerOptions JsonOptions =
        new() { PropertyNameCaseInsensitive = true };

    public ModManifest LoadManifest(string filePath)
    {
        if (!File.Exists(filePath))
        {
            throw new FileNotFoundException(
                "Mod manifest was not found.", filePath);
        }

        string json = File.ReadAllText(filePath);

        var manifest = JsonSerializer.Deserialize<ModManifest>(
            json, JsonOptions);

        if (manifest is null)
        {
            throw new InvalidDataException(
                "The mod manifest is invalid.");
        }

        return manifest;
    }

    public DependencyReport Analyze(ModManifest manifest)
    {
        return new DependencyReport(
            manifest.Name,
            manifest.Dependencies
        );
    }

    public void PrintReport(DependencyReport report)
    {
        Console.WriteLine($"Mod: {report.ModName}");
        Console.WriteLine("Dependencies:");

        foreach (var dependency in report.Dependencies)
        {
            string requirement = dependency.Required
                ? "Required"
                : "Optional";

            Console.WriteLine(
                $"- {dependency.Name} | Version: {dependency.Version}" +
                $" | Platform: {dependency.Platform}" +
                $" | {requirement}");

            if (!string.IsNullOrWhiteSpace(dependency.SourceUrl))
            {
                Console.WriteLine(
                    $"  Source: {dependency.SourceUrl}");
            }
        }
    }
}
