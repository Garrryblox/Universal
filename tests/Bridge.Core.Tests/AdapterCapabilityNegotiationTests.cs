using Bridge.Core.Translation;
using Xunit;

namespace Bridge.Core.Tests;

public sealed class AdapterCapabilityNegotiationTests
{
    [Fact]
    public void CompleteNegotiationResponseIsAccepted()
    {
        var request = new AdapterCapabilityRequest(TargetPlatform.PC,
            new HashSet<string> { "CustomRoles", "CustomRpc" });
        var response = new AdapterCapabilityResponse(TargetPlatform.PC,
            new HashSet<string> { "CustomRoles" },
            new HashSet<string> { "CustomRpc" },
            "Descriptor-only adapter declares support boundary.");

        Assert.Empty(AdapterCapabilityNegotiation.Validate(request, response));
    }

    [Fact]
    public void NegotiationRejectsTargetMismatchAndOverlappingResults()
    {
        var request = new AdapterCapabilityRequest(TargetPlatform.PC,
            new HashSet<string> { "CustomRoles" });
        var response = new AdapterCapabilityResponse(TargetPlatform.Android,
            new HashSet<string> { "CustomRoles" },
            new HashSet<string> { "CustomRoles" },
            "Test evidence.");

        var errors = AdapterCapabilityNegotiation.Validate(request, response);

        Assert.Contains(errors, error => error.Contains("target does not match", StringComparison.Ordinal));
        Assert.Contains(errors, error => error.Contains("both accepted and unsupported", StringComparison.Ordinal));
    }

    [Fact]
    public void NegotiationRejectsOmittedAndUnrequestedFeatures()
    {
        var request = new AdapterCapabilityRequest(TargetPlatform.iOS,
            new HashSet<string> { "CustomRoles", "CustomRpc" });
        var response = new AdapterCapabilityResponse(TargetPlatform.iOS,
            new HashSet<string> { "CustomRoles", "RuntimeCodeLoading" },
            new HashSet<string>(),
            "Evidence.");

        var errors = AdapterCapabilityNegotiation.Validate(request, response);

        Assert.Contains(errors, error => error.Contains("unrequested", StringComparison.Ordinal));
        Assert.Contains(errors, error => error.Contains("no negotiation result", StringComparison.Ordinal));
    }

    [Fact]
    public void NegotiationRequiresRequestResponseAndEvidence()
    {
        Assert.Contains("Capability request is required.",
            AdapterCapabilityNegotiation.Validate(null, null));
        var request = new AdapterCapabilityRequest(TargetPlatform.PC, new HashSet<string>());
        Assert.Contains("Capability response is required.",
            AdapterCapabilityNegotiation.Validate(request, null));
    }

    [Fact]
    public void NegotiationRejectsBlankFeatureIdentifiers()
    {
        var request = new AdapterCapabilityRequest(TargetPlatform.PC,
            new HashSet<string> { "CustomRoles", " " });
        var response = new AdapterCapabilityResponse(TargetPlatform.PC,
            new HashSet<string> { "CustomRoles" },
            new HashSet<string> { " " },
            "Evidence.");

        var errors = AdapterCapabilityNegotiation.Validate(request, response);

        Assert.Contains(errors, error => error.Contains("cannot contain blank identifiers", StringComparison.Ordinal));
    }
}
