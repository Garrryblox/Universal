namespace Bridge.Core.AutoFix;

/// <summary>
/// Classifies known mod technologies from assembly identity names.
/// These hints are indicators only and do not establish runtime compatibility.
/// </summary>
public static class AssemblyTechnologyClassifier
{
    public static IReadOnlyList<string> Classify(IEnumerable<string> assemblyNames)
    {
        ArgumentNullException.ThrowIfNull(assemblyNames);
        var names = assemblyNames.Where(name => !string.IsNullOrWhiteSpace(name)).ToArray();
        var hints = new List<string>();

        AddHint(hints, names, "Among Us / game assemblies", "Assembly-CSharp", "AmongUs");
        AddHint(hints, names, "Unity runtime", "UnityEngine", "Unity");
        AddHint(hints, names, "BepInEx plugin framework", "BepInEx");
        AddHint(hints, names, "Harmony patching library", "0Harmony", "Harmony");

        return hints;
    }

    private static void AddHint(
        ICollection<string> hints, IEnumerable<string> assemblyNames, string label, params string[] tokens)
    {
        // Match complete assembly identities or versioned names, never arbitrary substrings.
        if (assemblyNames.Any(name => tokens.Any(token =>
                name.Equals(token, StringComparison.OrdinalIgnoreCase) ||
                name.StartsWith(token + ".", StringComparison.OrdinalIgnoreCase))))
        {
            hints.Add(label);
        }
    }
}
