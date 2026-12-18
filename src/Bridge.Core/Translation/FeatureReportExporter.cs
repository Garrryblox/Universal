using System.Text.Json;

namespace Bridge.Core.Translation;

public sealed class FeatureReportExporter
{
    public async Task ExportAsync(
        IEnumerable<FeatureSupportReport> reports,
        string outputPath)
    {
        var options = new JsonSerializerOptions
        {
            WriteIndented = true
        };

        var json = JsonSerializer.Serialize(reports, options);

        await File.WriteAllTextAsync(outputPath, json);
    }
}
