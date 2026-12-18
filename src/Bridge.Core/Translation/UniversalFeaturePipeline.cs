namespace Bridge.Core.Translation;

public sealed class UniversalFeaturePipeline
{
    private readonly UniversalFeatureMapper _mapper;
    private readonly UniversalFeatureSerializer _serializer;

    public UniversalFeaturePipeline()
    {
        _mapper = new UniversalFeatureMapper();
        _serializer = new UniversalFeatureSerializer();
    }

    public async Task ConvertAsync(
        string featureName,
        string outputPath,
        IReadOnlyDictionary<string, string>? properties = null)
    {
        var feature = _mapper.Map(featureName, properties);

        await _serializer.SaveAsync(feature, outputPath);
    }
}
