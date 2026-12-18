using Bridge.Core.Translation;
using Xunit;

namespace Bridge.Core.Tests;

public sealed class UniversalUiDeclarationValidatorTests
{
    [Fact]
    public void ValidatorAcceptsValidNestedDeclaration()
    {
        var tree = new UniversalUiDeclaration(
            "root",
            UniversalUiElementType.Container,
            "Options",
            new Dictionary<string, string>(),
            new[]
            {
                new UniversalUiDeclaration(
                    "enabled",
                    UniversalUiElementType.Toggle,
                    "Enabled",
                    new Dictionary<string, string> { ["binding"] = "feature.enabled" })
            });

        Assert.Empty(new UniversalUiDeclarationValidator().Validate(tree));
    }

    [Fact]
    public void ValidatorReportsDuplicateIdsAndMissingLabels()
    {
        var tree = new UniversalUiDeclaration(
            "root",
            UniversalUiElementType.Container,
            " ",
            new Dictionary<string, string>(),
            new[]
            {
                new UniversalUiDeclaration(
                    "root",
                    UniversalUiElementType.Button,
                    "Apply",
                    new Dictionary<string, string>())
            });

        var errors = new UniversalUiDeclarationValidator().Validate(tree);

        Assert.Contains(errors, error => error.Contains("label is required", StringComparison.Ordinal));
        Assert.Contains(errors, error => error.Contains("Duplicate element ID", StringComparison.Ordinal));
    }

    [Fact]
    public void ValidatorRejectsMissingRoot()
    {
        var errors = new UniversalUiDeclarationValidator().Validate(null);

        Assert.Contains("UI declaration is required.", errors);
    }
}
