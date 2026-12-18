namespace Bridge.Core.Translation;

public sealed class BatchFeatureAnalyzer
{
    private readonly FeatureSupportAnalyzer _analyzer;

    public BatchFeatureAnalyzer(FeatureSupportAnalyzer analyzer)
    {
        _analyzer = analyzer;
    }

    public IReadOnlyList<FeatureSupportReport> Analyze(
        IEnumerable<string> featureNames,
        TargetPlatform target)
    {
        return featureNames
            .Select(featureName => _analyzer.Analyze(featureName, target))
            .ToList();
    }
}
