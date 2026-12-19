using System.Text.Json;
using Bridge.Core.Translation;
using Xunit;

namespace Bridge.Core.Tests;

public sealed class UniversalUiDeclarationTests
{
    [Fact]
    public void UiDeclarationRoundTripsAsPlatformNeutralMetadata()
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
        Assert.DoesNotContain("TargetPlatform", json, StringComparison.Ordinal);
    }

    [Fact]
    public void ValidatorRejectsDuplicateIdsAndEmptyLabels()
    {
        var root = new UniversalUiDeclaration("same", UniversalUiElementType.Container,
            "Root", new Dictionary<string, string>(),
            new[]
            {
                new UniversalUiDeclaration("same", UniversalUiElementType.Text,
                    " ", new Dictionary<string, string>())
            });

        var errors = new UniversalUiDeclarationValidator().Validate(root);

        Assert.Contains(errors, error => error.Contains("Duplicate element ID", StringComparison.Ordinal));
        Assert.Contains(errors, error => error.Contains("label is required", StringComparison.Ordinal));
    }

    [Fact]
    public void ValidatorRejectsNullDeclarationAndNullChild()
    {
        Assert.Contains("UI declaration is required.",
            new UniversalUiDeclarationValidator().Validate(null));

        var root = new UniversalUiDeclaration("root", UniversalUiElementType.Container,
            "Root", new Dictionary<string, string>(),
            new UniversalUiDeclaration[] { null! });

        Assert.Contains(new UniversalUiDeclarationValidator().Validate(root),
            error => error.Contains("null child", StringComparison.Ordinal));
    }

    [Fact]
    public void ValidatorEnforcesMaximumNestingDepth()
    {
        UniversalUiDeclaration node = new("leaf", UniversalUiElementType.Text,
            "Leaf", new Dictionary<string, string>());
        for (var i = 0; i < 66; i++)
            node = new UniversalUiDeclaration($"node-{i}", UniversalUiElementType.Container,
                "Node", new Dictionary<string, string>(), new[] { node });

        Assert.Contains(new UniversalUiDeclarationValidator().Validate(node),
            error => error.Contains("64-level limit", StringComparison.Ordinal));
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
