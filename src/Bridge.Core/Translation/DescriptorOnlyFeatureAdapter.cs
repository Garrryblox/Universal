namespace Bridge.Core.Translation;

/// <summary>
/// Produces an explicit, non-executable plan for features that have not yet
/// received a verified platform runtime implementation.
/// </summary>
public sealed class DescriptorOnlyFeatureAdapter : IPlatformFeatureAdapter
{
    private readonly HashSet<string> _featureTypes;

    public DescriptorOnlyFeatureAdapter(
        string adapterId,
        TargetPlatform target,
        IEnumerable<string> featureTypes)
    {
        if (string.IsNullOrWhiteSpace(adapterId))
            throw new ArgumentException("Adapter ID cannot be empty.", nameof(adapterId));

        ArgumentNullException.ThrowIfNull(featureTypes);

        AdapterId = adapterId;
        Target = target;
        _featureTypes = new HashSet<string>(
            featureTypes.Where(type => !string.IsNullOrWhiteSpace(type)),
            StringComparer.OrdinalIgnoreCase);

        if (_featureTypes.Count == 0)
            throw new ArgumentException("At least one feature type is required.", nameof(featureTypes));
    }

    public string AdapterId { get; }
    public TargetPlatform Target { get; }

    public bool CanHandle(UniversalFeature feature)
    {
        ArgumentNullException.ThrowIfNull(feature);
        return _featureTypes.Contains(feature.FeatureType);
    }

    public PlatformAdapterPlan CreatePlan(UniversalFeature feature)
    {
        ArgumentNullException.ThrowIfNull(feature);

        if (!CanHandle(feature))
            throw new ArgumentException("This adapter cannot handle the supplied feature.", nameof(feature));

        return new PlatformAdapterPlan(
            feature.FeatureId,
            feature.FeatureType,
            Target,
            PlatformAdapterStatus.DescriptorOnly,
            AdapterId,
            $"A {Target} descriptor was generated for '{feature.FeatureType}'. " +
            "This is not executable mod code; platform runtime integration remains unimplemented.",
            ProducesExecutableCode: false);
    }
}
