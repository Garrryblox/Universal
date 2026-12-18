namespace Bridge.Core.ApiMapping;

public sealed record ApiMappingRule(
    string SourceApi,
    string SourcePlatform,
    string UniversalApi,
    string TargetPlatform,
    string Description
);
