namespace Bridge.Core.AutoFix;

public sealed class AutoFixEngine
{
    private readonly List<FixRule> _rules = new();

    public void RegisterRule(FixRule rule)
    {
        if (string.IsNullOrWhiteSpace(rule.RuleId))
        {
            throw new ArgumentException("Rule ID cannot be empty.");
        }

        _rules.Add(rule);
    }

    public IReadOnlyList<FixRule> GetRules()
    {
        return _rules.AsReadOnly();
    }

    public ModFeature ApplyFix(
        ModFeature feature,
        string targetPlatform)
    {
        var matchingRule = _rules.FirstOrDefault(rule =>
            rule.SourceFeature == feature.FeatureType);

        if (matchingRule is null)
        {
            return feature with { Platform = targetPlatform };
        }

        return feature with
        {
            FeatureType = matchingRule.TargetFeature,
            Platform = targetPlatform
        };
    }
}
