namespace Bridge.Core.Translation;

/// <summary>
/// Serializable, platform-neutral role definition metadata.
/// It does not register roles with a game client or implement abilities.
/// </summary>
public sealed record UniversalRoleDeclaration(
    string RoleId,
    string Name,
    string Description,
    IReadOnlyDictionary<string, string> Properties,
    IReadOnlyList<string> AbilityIds);
