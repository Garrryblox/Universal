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
            SupportsHarmonyPatches: true
        ));

        registry.Register(new PlatformCapabilities(
            TargetPlatform.Android,
            SupportsCustomRoles: true,
            SupportsCustomRpc: true,
            SupportsCustomUi: true,
            SupportsRuntimeCodeLoading: false,
            SupportsHarmonyPatches: false
        ));

        registry.Register(new PlatformCapabilities(
            TargetPlatform.iOS,
            SupportsCustomRoles: false,
            SupportsCustomRpc: false,
            SupportsCustomUi: false,
            SupportsRuntimeCodeLoading: false,
            SupportsHarmonyPatches: false
        ));

        return registry;
    }
}
