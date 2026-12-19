namespace Bridge.Core.Translation;

/// <summary>
/// Platform-neutral declaration of an RPC message shape. This is schema metadata,
/// not a network transport, game hook, or executable adapter.
/// </summary>
public sealed record UniversalRpcDeclaration(
    string RpcId,
    string Name,
    UniversalRpcDirection Direction,
    IReadOnlyDictionary<string, string> PayloadSchema,
    IReadOnlyList<string> RequiredFields);

public enum UniversalRpcDirection
{
    ClientToHost,
    HostToClients,
    Bidirectional
}
