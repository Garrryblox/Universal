namespace Bridge.Core.Translation;

public sealed class FeatureTranslationEngine
{
    private readonly List<IFeatureTranslator> _translators = new();

    public void Register(IFeatureTranslator translator)
    {
        _translators.Add(translator);
    }

    public UniversalFeature Translate(
        UniversalFeature feature,
        string sourcePlatform,
        string targetPlatform)
    {
        var translator = _translators.FirstOrDefault(item =>
            item.SourcePlatform.Equals(
                sourcePlatform,
                StringComparison.OrdinalIgnoreCase) &&
            item.TargetPlatform.Equals(
                targetPlatform,
                StringComparison.OrdinalIgnoreCase) &&
            item.CanTranslate(feature));

        if (translator is null)
        {
            throw new NotSupportedException(
                $"No translator found for feature '{feature.FeatureType}' " +
                $"from {sourcePlatform} to {targetPlatform}.");
        }

        return translator.Translate(feature);
    }
}
