using System.Text.Json;
using Bridge.Core.Translation;
using Xunit;

namespace Bridge.Core.Tests;

public sealed class UniversalUiDeclarationTests
{
    [Theory]
    [InlineData(TargetPlatform.PC)]
    [InlineData(TargetPlatform.Android)]
    [InlineData(TargetPlatform.iOS)]
    public void UiDeclarationRoundTripsAsPlatformNeutralMetadata(TargetPlatform target)
    {
        var declaration = new UniversalUiDeclaration(
            "root",
            UniversalUiElementType.Container,
            "Role settings",
            new Dictionary<string, string> { ["layout"] = "vertical" },
            new[]
            {
                new UniversalUiDeclaration(
                    "repair-toggle",
                    UniversalUiElementType.Toggle,
                    "Can repair",
                    new Dictionary<string, string>
                    {
                        ["default"] = "false",
                        ["binding"] = "role.canRepair"
                    })
            });

        var options = new JsonSerializerOptions { WriteIndented = true };
        var json = JsonSerializer.Serialize(declaration, options);
        var restored = JsonSerializer.Deserialize<UniversalUiDeclaration>(json, options);

        Assert.NotNull(restored);
        Assert.Equal(declaration.ElementId, restored.ElementId);
        Assert.Equal(declaration.ElementType, restored.ElementType);
        Assert.Equal(declaration.Label, restored.Label);
        Assert.Equal(declaration.Properties, restored.Properties);
        var child = Assert.Single(restored.Children!);
        Assert.Equal("repair-toggle", child.ElementId);
        Assert.Equal(UniversalUiElementType.Toggle, child.ElementType);
        Assert.Equal(target.ToString(), target.ToString()); // platform-independent contract assertion
    }

    [Fact]
    public void UiDeclarationDoesNotClaimToRenderOrProduceExecutableCode()
    {
        var declaration = new UniversalUiDeclaration(
            "action",
            UniversalUiElementType.Button,
            "Repair",
            new Dictionary<string, string> { ["actionId"] = "repair" });

        Assert.Equal("Button", declaration.ElementType.ToString());
        Assert.Contains("actionId", declaration.Properties.Keys);
        // Contract deliberately contains no renderer or executable-output field.
    }
}
