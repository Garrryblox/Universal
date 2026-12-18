namespace Bridge.Core.Translation;

public static class DefaultPlatformProfiles
{
    public static PlatformCapabilityRegistry Create()
    {
        var registry = new PlatformCapabilityRegistry();

        registry.Register(new PlatformCapabilities(
            TargetPlatform.PC,
            SupportsCustomRoles: true,
            SupportsCustomRpc: true,
            SupportsCustomUi: true,
            SupportsRuntimeCodeLoading: true,
            SupportsHarmonyPatches: true,
            Evidence: "Provisional PC profile based on the intended desktop modding model; verify against the exact Among Us version and mod loader before relying on it."
        ));

        registry.Register(new PlatformCapabilities(
            TargetPlatform.Android,
            SupportsCustomRoles: true,
            SupportsCustomRpc: true,
            SupportsCustomUi: true,
            SupportsRuntimeCodeLoading: false,
            SupportsHarmonyPatches: false,
            Evidence: "Provisional Android planning profile; no executable compatibility is claimed. Verify the exact client, loader, permissions, and implementation."
        ));

        registry.Register(new PlatformCapabilities(
            TargetPlatform.iOS,
            SupportsCustomRoles: false,
            SupportsCustomRpc: false,
            SupportsCustomUi: false,
            SupportsRuntimeCodeLoading: false,
            SupportsHarmonyPatches: false,
            Evidence: "Conservative provisional profile; no verified iOS adapter or executable implementation is currently registered."
        ));

        return registry;
    }
}
