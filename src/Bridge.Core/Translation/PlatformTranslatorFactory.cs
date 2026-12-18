namespace Bridge.Core.Translation;

public static class PlatformTranslatorFactory
{
    private static readonly string[] PcFeatures =
    {
        "CustomRoles",
        "CustomRpc",
        "CustomUi",
        "RuntimeCodeLoading",
        "HarmonyPatches"
    };

    private static readonly string[] AndroidFeatures =
    {
        "CustomRoles",
        "CustomRpc",
        "CustomUi"
    };

    private static readonly string[] IosFeatures =
    {
    };

    public static FeatureTranslationEngine Create()
    {
        var engine = new FeatureTranslationEngine();

        engine.Register(new PlatformInstructionTranslator(
            "PC", PcFeatures));

        engine.Register(new PlatformInstructionTranslator(
            "Android", AndroidFeatures));

        engine.Register(new PlatformInstructionTranslator(
            "iOS", IosFeatures));

        return engine;
    }
}
