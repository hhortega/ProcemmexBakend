using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using Procemmex.Api.Security;
using Procemmex.Application;
using Procemmex.Domain;

namespace Procemmex.Api.Controllers;

[ApiController, Route("api/auth")]
public sealed class AuthController(IIndustrialData db, IConfiguration configuration) : ControllerBase
{
    [AllowAnonymous, HttpGet("bootstrap-status")]
    public async Task<object> BootstrapStatus(CancellationToken ct) => new { required = !await db.Users.AnyAsync(ct) };

    [AllowAnonymous, HttpPost("bootstrap")]
    public async Task<ActionResult<AuthResponse>> Bootstrap(BootstrapRequest request, CancellationToken ct)
    {
        if (await db.Users.AnyAsync(ct)) return Conflict("La inicialización ya fue realizada.");
        var validation = Validate(request.UserName, request.Password); if (validation is not null) return BadRequest(validation);
        var role = await db.Roles.FirstOrDefaultAsync(x => x.Name == "Administrador", ct);
        if (role is null) { role = new Role { Name = "Administrador" }; db.Add(role); }
        var user = new User { UserName = request.UserName.Trim(), PasswordHash = AuthPassword.Hash(request.Password), Role = role, IsActive = true };
        db.Add(user); await db.SaveChangesAsync(ct); return Ok(CreateResponse(user, role.Name, null));
    }

    [AllowAnonymous, HttpPost("login")]
    public async Task<ActionResult<AuthResponse>> Login(LoginRequest request, CancellationToken ct)
    {
        var normalized = request.UserName.Trim();
        var user = await db.Users.Include(x => x.Role).SingleOrDefaultAsync(x => x.UserName == normalized, ct);
        if (user is null || !user.IsActive || !AuthPassword.Verify(request.Password, user.PasswordHash)) return Unauthorized(new { message = "Usuario o contraseña incorrectos." });
        var operatorId = await ResolveOperatorId(user, user.Role?.Name, ct);
        return Ok(CreateResponse(user, user.Role?.Name ?? "Sin rol", operatorId));
    }

    [HttpGet("me")]
    public async Task<ActionResult<AuthUser>> Me(CancellationToken ct)
    {
        if (!Guid.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var id)) return Unauthorized();
        var user = await db.Users.Include(x => x.Role).SingleOrDefaultAsync(x => x.Id == id && x.IsActive, ct);
        if (user is null) return Unauthorized();
        var operatorId = await ResolveOperatorId(user, user.Role?.Name, ct);
        return Ok(new AuthUser(user.Id, user.UserName, user.Role?.Name ?? "Sin rol", operatorId));
    }

    private async Task<Guid?> ResolveOperatorId(User user, string? roleName, CancellationToken ct)
    {
        if (user.OperatorId.HasValue && await db.Operators.AnyAsync(x => x.Id == user.OperatorId && x.IsActive, ct)) return user.OperatorId;
        var normalized = user.UserName.Trim();
        var existing = await db.Operators.FirstOrDefaultAsync(x => x.IsActive && (x.EmployeeNumber == normalized || x.Name == normalized), ct);
        if (existing is not null) { user.OperatorId = existing.Id; await db.SaveChangesAsync(ct); return existing.Id; }
        if (!string.Equals(roleName, "Operador", StringComparison.OrdinalIgnoreCase) && !string.Equals(roleName, "Operator", StringComparison.OrdinalIgnoreCase)) return null;
        var created = new Operator { EmployeeNumber = normalized, Name = normalized, IsActive = true };
        db.Add(created); user.OperatorId = created.Id; await db.SaveChangesAsync(ct); return created.Id;
    }

    private AuthResponse CreateResponse(User user, string role, Guid? operatorId)
    {
        var jwt = configuration.GetSection("Jwt"); var expires = DateTime.UtcNow.AddHours(8);
        var claims = new List<Claim> { new(ClaimTypes.NameIdentifier, user.Id.ToString()), new(ClaimTypes.Name, user.UserName), new(ClaimTypes.Role, role) }; if (operatorId.HasValue) claims.Add(new Claim("operator_id", operatorId.Value.ToString()));
        var credentials = new SigningCredentials(new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwt["Key"]!)), SecurityAlgorithms.HmacSha256);
        var token = new JwtSecurityToken(jwt["Issuer"], jwt["Audience"], claims, expires: expires, signingCredentials: credentials);
        return new AuthResponse(new JwtSecurityTokenHandler().WriteToken(token), expires, new AuthUser(user.Id, user.UserName, role, operatorId));
    }

    private static string? Validate(string userName, string password) => string.IsNullOrWhiteSpace(userName) ? "El usuario es obligatorio." : password.Length < 10 ? "La contraseña debe tener al menos 10 caracteres." : null;
}

public sealed record LoginRequest(string UserName, string Password);
public sealed record BootstrapRequest(string UserName, string Password);
public sealed record AuthUser(Guid Id, string UserName, string Role, Guid? OperatorId);
public sealed record AuthResponse(string Token, DateTime ExpiresAt, AuthUser User);
