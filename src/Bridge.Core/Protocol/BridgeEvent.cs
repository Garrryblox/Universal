namespace Bridge.Core.Protocol;

public sealed record BridgeEvent(
    string EventId,
    string EventType,
    string PlayerId,
    string Payload
);
