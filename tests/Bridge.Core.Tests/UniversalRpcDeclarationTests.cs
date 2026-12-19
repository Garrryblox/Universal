using System.Text.Json;
using Bridge.Core.Translation;
using Xunit;

namespace Bridge.Core.Tests;

public sealed class UniversalRpcDeclarationTests
{
    [Fact]
    public void RpcDeclarationRoundTripsMessageShape()
    {
        var declaration = new UniversalRpcDeclaration(
            "rpc-repair-01",
            "RepairRequest",
            UniversalRpcDirection.ClientToHost,
            new Dictionary<string, string>
            {
                ["playerId"] = "string",
                ["roomId"] = "int"
            },
            new[] { "playerId", "roomId" });

        var json = JsonSerializer.Serialize(declaration);
        var restored = JsonSerializer.Deserialize<UniversalRpcDeclaration>(json);

        Assert.NotNull(restored);
        Assert.Equal(declaration.RpcId, restored.RpcId);
        Assert.Equal(declaration.Name, restored.Name);
        Assert.Equal(declaration.Direction, restored.Direction);
        Assert.Equal(declaration.PayloadSchema, restored.PayloadSchema);
        Assert.Equal(declaration.RequiredFields, restored.RequiredFields);
    }

    [Fact]
    public void ValidatorAcceptsValidRpcSchema()
    {
        var declaration = new UniversalRpcDeclaration(
            "rpc-1",
            "Ping",
            UniversalRpcDirection.Bidirectional,
            new Dictionary<string, string> { ["nonce"] = "uint" },
            new[] { "nonce" });

        Assert.Empty(new UniversalRpcDeclarationValidator().Validate(declaration));
    }

    [Fact]
    public void ValidatorRejectsMissingRequiredFieldAndBlankType()
    {
        var declaration = new UniversalRpcDeclaration(
            "rpc-1",
            "Ping",
            UniversalRpcDirection.ClientToHost,
            new Dictionary<string, string> { ["nonce"] = " " },
            new[] { "missing", "nonce" });

        var errors = new UniversalRpcDeclarationValidator().Validate(declaration);

        Assert.Contains(errors, error => error.Contains("absent from the payload schema", StringComparison.Ordinal));
        Assert.Contains(errors, error => error.Contains("type is required", StringComparison.Ordinal));
    }

    [Fact]
    public void ValidatorRejectsBlankIdentifiersInvalidDirectionAndDuplicateRequiredFields()
    {
        var declaration = new UniversalRpcDeclaration(
            " ", " ", (UniversalRpcDirection)999,
            new Dictionary<string, string> { ["id"] = "string" },
            new[] { "id", "id", " " });

        var errors = new UniversalRpcDeclarationValidator().Validate(declaration);

        Assert.Contains(errors, error => error.Contains("RPC ID is required", StringComparison.Ordinal));
        Assert.Contains(errors, error => error.Contains("RPC name is required", StringComparison.Ordinal));
        Assert.Contains(errors, error => error.Contains("direction is invalid", StringComparison.Ordinal));
        Assert.Contains(errors, error => error.Contains("Duplicate RPC required field", StringComparison.Ordinal));
        Assert.Contains(errors, error => error.Contains("cannot be empty", StringComparison.Ordinal));
    }

    [Fact]
    public void ValidatorRejectsNullDeclaration()
    {
        Assert.Contains("RPC declaration is required.",
            new UniversalRpcDeclarationValidator().Validate(null));
    }
}
