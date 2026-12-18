namespace Bridge.Core.Translation;

public sealed class PlatformFeatureAdapterRegistry
{
    private readonly List<IPlatformFeatureAdapter> _adapters = new();

    public void Register(IPlatformFeatureAdapter adapter)
    {
        ArgumentNullException.ThrowIfNull(adapter);

        if (string.IsNullOrWhiteSpace(adapter.AdapterId))
            throw new ArgumentException("Adapter ID cannot be empty.", nameof(adapter));

        if (_adapters.Any(existing =>
            existing.Target == adapter.Target &&
            existing.AdapterId.Equals(adapter.AdapterId, StringComparison.OrdinalIgnoreCase)))
        {
            throw new InvalidOperationException(
                $"Adapter '{adapter.AdapterId}' is already registered for {adapter.Target}.");
        }

        _adapters.Add(adapter);
    }

    public PlatformAdapterPlan CreatePlan(
        UniversalFeature feature,
        TargetPlatform target)
    {
        ArgumentNullException.ThrowIfNull(feature);

        var adapter = _adapters.FirstOrDefault(candidate =>
            candidate.Target == target && candidate.CanHandle(feature));

        if (adapter is null)
        {
            return new PlatformAdapterPlan(
                feature.FeatureId,
                feature.FeatureType,
                target,
                PlatformAdapterStatus.Unsupported,
                "none",
                $"No adapter is registered for feature '{feature.FeatureType}' on {target}.",
                ProducesExecutableCode: false);
        }

        var plan = adapter.CreatePlan(feature)
            ?? throw new InvalidOperationException($"Adapter '{adapter.AdapterId}' returned a null plan.");

        if (plan.Target != target ||
            !plan.FeatureId.Equals(feature.FeatureId, StringComparison.Ordinal) ||
            !plan.FeatureType.Equals(feature.FeatureType, StringComparison.OrdinalIgnoreCase) ||
            !plan.AdapterId.Equals(adapter.AdapterId, StringComparison.Ordinal))
        {
            throw new InvalidOperationException(
                $"Adapter '{adapter.AdapterId}' returned a plan for a different target, feature, or adapter.");
        }

        if (string.IsNullOrWhiteSpace(plan.Explanation))
            throw new InvalidOperationException("An adapter plan must include an explanation.");

        if ((plan.Status == PlatformAdapterStatus.Unsupported ||
             plan.Status == PlatformAdapterStatus.DescriptorOnly) &&
            plan.ProducesExecutableCode)
        {
            throw new InvalidOperationException(
                $"{plan.Status} adapter plans cannot claim to produce executable code.");
        }

        return plan;
    }
}
