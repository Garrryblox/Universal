namespace Bridge.Core.Translation;

public interface IPlatformFeatureAdapter
{
    string AdapterId { get; }
    TargetPlatform Target { get; }
    bool CanHandle(UniversalFeature feature);
    PlatformAdapterPlan CreatePlan(UniversalFeature feature);
}
