using Bridge.Core.AutoFix;
namespace Bridge.Core.Dependencies;

public sealed record DependencyResolution(
    string Name,
    string RequiredVersion,
    string Platform,
    bool IsDeclared,
    string Status
);

public sealed class DependencyResolver
{
    public IReadOnlyList<DependencyResolution> Resolve(
        DllAnalysisResult analysis,
        ModManifest manifest,
        string targetPlatform)
    {
        var results = new List<DependencyResolution>();

        foreach (var reference in analysis.References)
        {
            var declared = manifest.Dependencies.FirstOrDefault(
                dependency =>
                    string.Equals(
                        dependency.Name,
                        reference.Name,
                        StringComparison.OrdinalIgnoreCase));

            bool isDeclared = declared is not null;

            string status = isDeclared
                ? "Declared dependency"
                : "Unclassified assembly reference";

            string requiredVersion = declared?.Version
                ?? reference.Version;

            string platform = declared?.Platform
                ?? targetPlatform;

            results.Add(new DependencyResolution(
                reference.Name,
                requiredVersion,
                platform,
                isDeclared,
                status
            ));
        }

        return results;
    }
}
