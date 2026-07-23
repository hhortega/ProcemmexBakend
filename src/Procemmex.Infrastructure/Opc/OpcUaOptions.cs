using Opc.Ua;

namespace Procemmex.Infrastructure.Opc;

public sealed class OpcUaOptions
{
    public const string SectionName = "OpcUa";
    public string EndpointUrl { get; set; } = "opc.tcp://localhost:49320";
    public bool UseSecurity { get; set; }
    public string SecurityMode { get; set; } = "None";
    public string SecurityPolicy { get; set; } = "None";
    public bool UseAnonymousLogin { get; set; } = true;
    public string Username { get; set; } = "";
    public string ProtectedPassword { get; set; } = "";
    public bool AutoAcceptUntrustedCertificates { get; set; }
    public string ApplicationName { get; set; } = "Procemmex.Worker";
    public int SessionTimeoutSeconds { get; set; } = 60;
    public int ReconnectInitialDelaySeconds { get; set; } = 2;
    public int ReconnectMaximumDelaySeconds { get; set; } = 60;
    public string ApplicationCertificateStorePath { get; set; } = "%ProgramData%/Procemmex/pki/own";
    public string ApplicationCertificateSubjectName { get; set; } = "CN=Procemmex.Worker";
    public string TrustedPeerStorePath { get; set; } = "%ProgramData%/Procemmex/pki/trusted";
    public string TrustedIssuerStorePath { get; set; } = "%ProgramData%/Procemmex/pki/issuers";
    public string RejectedCertificateStorePath { get; set; } = "%ProgramData%/Procemmex/pki/rejected";
}

public static class OpcUaConnectionPolicy
{
    public static MessageSecurityMode ParseMode(OpcUaOptions options)
    {
        if (!Enum.TryParse<MessageSecurityMode>(options.SecurityMode, true, out var mode)) throw new InvalidOperationException($"OpcUa:SecurityMode '{options.SecurityMode}' no es válido. Use None, Sign o SignAndEncrypt.");
        if (!options.UseSecurity && mode != MessageSecurityMode.None) throw new InvalidOperationException("OpcUa:SecurityMode debe ser None cuando UseSecurity=false.");
        if (options.UseSecurity && mode == MessageSecurityMode.None) throw new InvalidOperationException("OpcUa:SecurityMode debe ser Sign o SignAndEncrypt cuando UseSecurity=true. No se degradará a None.");
        return mode;
    }
    public static string ResolvePolicyUri(OpcUaOptions options)
    {
        if (Uri.TryCreate(options.SecurityPolicy, UriKind.Absolute, out _)) return options.SecurityPolicy;
        var field = typeof(SecurityPolicies).GetFields(System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Static).FirstOrDefault(x => x.Name.Equals(options.SecurityPolicy, StringComparison.OrdinalIgnoreCase) && x.FieldType == typeof(string));
        return field?.GetValue(null) as string ?? throw new InvalidOperationException($"OpcUa:SecurityPolicy '{options.SecurityPolicy}' no es válida.");
    }
    public static EndpointDescription SelectEndpoint(IEnumerable<EndpointDescription> endpoints, OpcUaOptions options)
    {
        var mode = ParseMode(options); var policy = ResolvePolicyUri(options);
        if (!options.UseSecurity && policy != SecurityPolicies.None) throw new InvalidOperationException("OpcUa:SecurityPolicy debe ser None cuando UseSecurity=false.");
        if (options.UseSecurity && policy == SecurityPolicies.None) throw new InvalidOperationException("OpcUa:SecurityPolicy no puede ser None cuando UseSecurity=true.");
        var endpoint = endpoints.Where(x => x.SecurityMode == mode && string.Equals(x.SecurityPolicyUri, policy, StringComparison.Ordinal)).OrderByDescending(x => x.SecurityLevel).FirstOrDefault();
        if (endpoint is not null) return endpoint;
        var offered = string.Join(", ", endpoints.Select(x => $"{x.SecurityMode}/{PolicyName(x.SecurityPolicyUri)}").Distinct());
        throw new InvalidOperationException(options.UseSecurity ? $"Kepware no ofrece el endpoint seguro solicitado {mode}/{options.SecurityPolicy}. Endpoints publicados: {offered}. No se usará None como alternativa." : $"Kepware no ofrece un endpoint sin seguridad None/None. Endpoints publicados: {offered}.");
    }
    private static string PolicyName(string uri) => uri.Split('#', '/').LastOrDefault() ?? uri;
}
