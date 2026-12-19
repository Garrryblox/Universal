namespace Bridge.Core.Translation;

public sealed class PlatformCapabilityRegistry
{
    private readonly Dictionary<TargetPlatform, PlatformCapabilities>
        _capabilities = new();

    public void Register(PlatformCapabilities capabilities)
    {
        ArgumentNullException.ThrowIfNull(capabilities);

        if (_capabilities.ContainsKey(capabilities.Platform))
            throw new InvalidOperationException(
                $"Capabilities are already registered for {capabilities.Platform}.");

        _capabilities.Add(capabilities.Platform, capabilities);
    }

    public PlatformCapabilities? Get(TargetPlatform platform)
    {
        return _capabilities.TryGetValue(platform, out var capabilities)
            ? capabilities
            : null;
    }

    public bool Supports(
        TargetPlatform platform,
        Func<PlatformCapabilities, bool> requirement)
    {
        var capabilities = Get(platform);

        return capabilities is not null && requirement(capabilities);
    }
}
