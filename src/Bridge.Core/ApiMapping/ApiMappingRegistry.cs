namespace Bridge.Core.ApiMapping;

public sealed class ApiMappingRegistry
{
    private readonly List<ApiMappingRule> _rules = new();

    public void Register(ApiMappingRule rule)
    {
        if (string.IsNullOrWhiteSpace(rule.SourceApi))
            throw new ArgumentException("Source API cannot be empty.");

        _rules.Add(rule);
    }

    public IReadOnlyList<ApiMappingRule> GetMappings()
    {
        return _rules.AsReadOnly();
    }

    public ApiMappingRule? FindMapping(
        string sourceApi,
        string sourcePlatform,
        string targetPlatform)
    {
        return _rules.FirstOrDefault(rule =>
            string.Equals(rule.SourceApi, sourceApi,
                StringComparison.OrdinalIgnoreCase) &&
            string.Equals(rule.SourcePlatform, sourcePlatform,
                StringComparison.OrdinalIgnoreCase) &&
            string.Equals(rule.TargetPlatform, targetPlatform,
                StringComparison.OrdinalIgnoreCase));
    }
}
