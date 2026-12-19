using System.Text.Json;
using Bridge.Core.Translation;
using Xunit;

namespace Bridge.Core.Tests;

public sealed class UniversalRoleDeclarationTests
{
    [Fact]
    public void RoleDeclarationRoundTripsAsNeutralMetadata()
    {
        var role = new UniversalRoleDeclaration(
            "role-engineer", "Engineer", "A role metadata fixture.",
            new Dictionary<string, string> { ["canRepair"] = "true" },
            new[] { "repair" });

        var json = JsonSerializer.Serialize(role);
        var restored = JsonSerializer.Deserialize<UniversalRoleDeclaration>(json);

        Assert.NotNull(restored);
        Assert.Equal(role.RoleId, restored.RoleId);
        Assert.Equal(role.Name, restored.Name);
        Assert.Equal(role.Description, restored.Description);
        Assert.Equal(role.Properties, restored.Properties);
        Assert.Equal(role.AbilityIds, restored.AbilityIds);
    }

    [Fact]
    public void ValidatorAcceptsValidRoleDeclaration()
    {
        var role = new UniversalRoleDeclaration(
            "role-1", "Medic", "Test role.",
            new Dictionary<string, string> { ["healing"] = "enabled" },
            new[] { "heal" });

        Assert.Empty(new UniversalRoleDeclarationValidator().Validate(role));
    }

    [Fact]
    public void ValidatorRejectsMissingAndDuplicateAbilityIds()
    {
        var role = new UniversalRoleDeclaration(
            " ", " ", " ",
            new Dictionary<string, string> { [" "] = " " },
            new[] { "heal", "HEAL", " " });

        var errors = new UniversalRoleDeclarationValidator().Validate(role);

        Assert.Contains(errors, error => error.Contains("Role ID is required", StringComparison.Ordinal));
        Assert.Contains(errors, error => error.Contains("Role name is required", StringComparison.Ordinal));
        Assert.Contains(errors, error => error.Contains("Role description is required", StringComparison.Ordinal));
        Assert.Contains(errors, error => error.Contains("property key cannot be empty", StringComparison.Ordinal));
        Assert.Contains(errors, error => error.Contains("property ' ' value cannot be empty", StringComparison.Ordinal));
        Assert.Contains(errors, error => error.Contains("Duplicate role ability ID", StringComparison.Ordinal));
        Assert.Contains(errors, error => error.Contains("ability ID cannot be empty", StringComparison.Ordinal));
    }

    [Fact]
    public void ValidatorRequiresRoleDeclaration()
    {
        Assert.Contains("Role declaration is required.",
            new UniversalRoleDeclarationValidator().Validate(null));
    }
}
