namespace Bridge.Core.Translation;

/// <summary>
/// Contract primitives for adapters to report lifecycle and capability negotiation.
/// This is descriptive coordination metadata; it does not load a game runtime.
/// </summary>
public enum AdapterLifecycleState
{
    Created,
    Initialized,
    Negotiated,
    Stopped
}

public sealed record AdapterCapabilityRequest(
    TargetPlatform Target,
    IReadOnlySet<string> RequestedFeatureTypes);

public sealed record AdapterCapabilityResponse(
    TargetPlatform Target,
    IReadOnlySet<string> AcceptedFeatureTypes,
    IReadOnlySet<string> UnsupportedFeatureTypes,
    string Evidence);

/// <summary>
/// Validates a negotiation response and its relation to the request.
/// </summary>
public static class AdapterCapabilityNegotiation
{
    public static IReadOnlyList<string> Validate(
        AdapterCapabilityRequest? request,
        AdapterCapabilityResponse? response)
    {
        var errors = new List<string>();
        if (request is null)
        {
            errors.Add("Capability request is required.");
            return errors;
        }
        if (response is null)
        {
            errors.Add("Capability response is required.");
            return errors;
        }
        if (request.Target != response.Target)
            errors.Add("Capability response target does not match the request.");
        if (request.RequestedFeatureTypes is null)
            errors.Add("Requested feature types are required.");
        if (response.AcceptedFeatureTypes is null)
            errors.Add("Accepted feature types are required.");
        if (response.UnsupportedFeatureTypes is null)
            errors.Add("Unsupported feature types are required.");
        if (string.IsNullOrWhiteSpace(response.Evidence))
            errors.Add("Capability evidence statement is required.");

        if (request.RequestedFeatureTypes is not null &&
            response.AcceptedFeatureTypes is not null &&
            response.UnsupportedFeatureTypes is not null)
        {
            var accepted = response.AcceptedFeatureTypes;
            var unsupported = response.UnsupportedFeatureTypes;
            if (accepted.Overlaps(unsupported))
                errors.Add("A feature type cannot be both accepted and unsupported.");

            foreach (var feature in accepted.Concat(unsupported))
                if (!request.RequestedFeatureTypes.Contains(feature))
                    errors.Add($"Negotiation returned unrequested feature type '{feature}'.");

            foreach (var feature in request.RequestedFeatureTypes)
                if (!accepted.Contains(feature) && !unsupported.Contains(feature))
                    errors.Add($"Requested feature type '{feature}' has no negotiation result.");
        }

        return errors;
    }
}
