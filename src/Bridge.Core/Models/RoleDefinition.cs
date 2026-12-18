namespace Bridge.Core.Models;

public sealed record RoleDefinition(
    string Id,
    string Name,
    string Description,
    string AbilityId,
    float CooldownSeconds,
    float DurationSeconds
);
