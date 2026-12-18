namespace Bridge.Core.AutoFix;

public sealed record FixRule(
    string RuleId,
    string Name,
    string Description,
    string SourceFeature,
    string TargetFeature
);
