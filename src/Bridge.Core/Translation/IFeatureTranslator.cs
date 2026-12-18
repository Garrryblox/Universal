namespace Bridge.Core.Translation;

public interface IFeatureTranslator
{
    string SourcePlatform { get; }

    string TargetPlatform { get; }

    bool CanTranslate(UniversalFeature feature);

    UniversalFeature Translate(UniversalFeature feature);
}
