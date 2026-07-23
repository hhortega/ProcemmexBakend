using Opc.Ua;
using Procemmex.Infrastructure.Opc;

namespace Procemmex.Tests;

public sealed class OpcSecurityTests
{
    [Fact]
    public void UnsecuredModeSelectsOnlyNoneNone()
    {
        var options = new OpcUaOptions { UseSecurity = false, SecurityMode = "None", SecurityPolicy = "None" };
        var endpoints = new[] { Endpoint(MessageSecurityMode.SignAndEncrypt, SecurityPolicies.Basic256Sha256), Endpoint(MessageSecurityMode.None, SecurityPolicies.None) };
        var selected = OpcUaConnectionPolicy.SelectEndpoint(endpoints, options);
        Assert.Equal(MessageSecurityMode.None, selected.SecurityMode); Assert.Equal(SecurityPolicies.None, selected.SecurityPolicyUri);
    }
    [Fact]
    public void SecureModeNeverFallsBackToNone()
    {
        var options = new OpcUaOptions { UseSecurity = true, SecurityMode = "SignAndEncrypt", SecurityPolicy = "Basic256Sha256" };
        var error = Assert.Throws<InvalidOperationException>(() => OpcUaConnectionPolicy.SelectEndpoint([Endpoint(MessageSecurityMode.None, SecurityPolicies.None)], options));
        Assert.Contains("No se usará None", error.Message);
    }
    [Fact]
    public void SecureModeSelectsExactConfiguredEndpoint()
    {
        var options = new OpcUaOptions { UseSecurity = true, SecurityMode = "Sign", SecurityPolicy = "Basic256Sha256" };
        var selected = OpcUaConnectionPolicy.SelectEndpoint([Endpoint(MessageSecurityMode.SignAndEncrypt, SecurityPolicies.Basic256Sha256), Endpoint(MessageSecurityMode.Sign, SecurityPolicies.Basic256Sha256)], options);
        Assert.Equal(MessageSecurityMode.Sign, selected.SecurityMode);
    }
    private static EndpointDescription Endpoint(MessageSecurityMode mode, string policy) => new() { EndpointUrl = "opc.tcp://localhost:49320", SecurityMode = mode, SecurityPolicyUri = policy, SecurityLevel = mode == MessageSecurityMode.None ? (byte)0 : (byte)10 };
}
