using System.Text.Json;

namespace Bridge.Core.Translation;

public sealed class UniversalFeatureSerializer
{
    private readonly JsonSerializerOptions _options = new()
    {
        WriteIndented = true
    };

    public string Serialize(UniversalFeature feature)
    {
        return JsonSerializer.Serialize(feature, _options);
    }

    public UniversalFeature? Deserialize(string json)
    {
        return JsonSerializer.Deserialize<UniversalFeature>(
            json,
            _options
        );
    }

    public async Task SaveAsync(
        UniversalFeature feature,
        string path)
    {
        var json = Serialize(feature);
        await File.WriteAllTextAsync(path, json);
    }
}
