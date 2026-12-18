using System.Text.Json;
using System.Text.Json.Serialization;

namespace Bridge.Core.UniversalFormat;

/// <summary>
/// Serializes compatibility reports with readable enum names for stable,
/// language-neutral consumption by external tools.
/// </summary>
public static class UniversalPackageCompatibilityReportSerializer
{
    private static readonly JsonSerializerOptions Options = CreateOptions();

    public static string Serialize(UniversalPackageCompatibilityReport report)
    {
        ArgumentNullException.ThrowIfNull(report);
        return JsonSerializer.Serialize(report, Options);
    }

    private static JsonSerializerOptions CreateOptions()
    {
        var options = new JsonSerializerOptions { WriteIndented = true };
        options.Converters.Add(new JsonStringEnumConverter());
        return options;
    }
}
