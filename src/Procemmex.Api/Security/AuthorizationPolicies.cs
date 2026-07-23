using Microsoft.AspNetCore.Authorization;

namespace Procemmex.Api.Security;

public static class AuthorizationPolicies
{
    public const string Administration = nameof(Administration);
    public const string Supervision = nameof(Supervision);
    public const string Production = nameof(Production);
    public const string Quality = nameof(Quality);
    public const string Execution = nameof(Execution);

    public static void AddIndustrialPolicies(this AuthorizationOptions options)
    {
        options.AddPolicy(Administration, policy => policy.RequireRole("Administrador", "Administrator"));
        options.AddPolicy(Supervision, policy => policy.RequireRole("Administrador", "Administrator", "Supervisor"));
        options.AddPolicy(Production, policy => policy.RequireRole("Administrador", "Administrator", "Supervisor", "Operador", "Operator"));
        options.AddPolicy(Quality, policy => policy.RequireRole("Administrador", "Administrator", "Supervisor", "Calidad", "Quality"));
        options.AddPolicy(Execution, policy => policy.RequireRole("Administrador", "Administrator", "Supervisor", "Operador", "Operator", "Calidad", "Quality"));
    }
}
