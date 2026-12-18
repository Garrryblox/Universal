namespace Bridge.Core.Translation;

public sealed record PlatformCapabilities(
    TargetPlatform Platform,
    bool SupportsCustomRoles,
    bool SupportsCustomRpc,
    bool SupportsCustomUi,
    bool SupportsRuntimeCodeLoading,
    bool SupportsHarmonyPatches,
    string Evidence = "Provisional planning assumption; not independently verified against the current game client.")
;
