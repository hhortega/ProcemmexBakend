using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using Microsoft.EntityFrameworkCore;
using Procemmex.Application;
using Procemmex.Domain;
using Procemmex.Api.Security;

namespace Procemmex.Api.Controllers;

[ApiController, Route("api/system-configuration"), Authorize(Roles = "Administrador")]
public sealed class SystemConfigurationController(IIndustrialData db) : ControllerBase
{
    [HttpPut("roles/{id:guid}")]
    public async Task<ActionResult<RoleDto>> UpdateRole(Guid id, CreateRole request, CancellationToken ct) { var item = await db.Roles.FirstOrDefaultAsync(x => x.Id == id, ct); if (item is null) return NotFound(); var name = request.Name.Trim(); if (await db.Roles.AnyAsync(x => x.Id != id && x.Name == name, ct)) return Conflict("Ya existe otro rol con el mismo nombre."); item.Name = name; await db.SaveChangesAsync(ct); return Ok(new RoleDto(item.Id, item.Name)); }

    [HttpPut("users/{id:guid}")]
    public async Task<ActionResult<UserDto>> UpdateUser(Guid id, UpdateUser request, CancellationToken ct) { var item = await db.Users.FirstOrDefaultAsync(x => x.Id == id, ct); if (item is null) return NotFound(); if (!await db.Roles.AnyAsync(x => x.Id == request.RoleId, ct)) return BadRequest("RoleId no existe."); if (request.OperatorId.HasValue && !await db.Operators.AnyAsync(x => x.Id == request.OperatorId && x.IsActive, ct)) return BadRequest("OperatorId no existe o está inactivo."); var normalized = request.UserName.Trim(); if (await db.Users.AnyAsync(x => x.Id != id && x.UserName == normalized, ct)) return Conflict("El nombre de usuario ya existe."); item.UserName = normalized; item.RoleId = request.RoleId; item.OperatorId = request.OperatorId; item.IsActive = request.IsActive; if (!string.IsNullOrWhiteSpace(request.Password)) { if (request.Password.Length < 10) return BadRequest("La contraseña debe tener al menos 10 caracteres."); item.PasswordHash = AuthPassword.Hash(request.Password); } await db.SaveChangesAsync(ct); var roleName = await db.Roles.Where(x => x.Id == item.RoleId).Select(x => x.Name).SingleAsync(ct); return Ok(new UserDto(item.Id, item.UserName, item.RoleId, roleName, item.IsActive, item.OperatorId)); }
    [HttpGet("opc-servers")]
    public Task<List<OpcServerDto>> OpcServers(CancellationToken ct) => db.OpcServers.OrderBy(x => x.Name).Select(x => new OpcServerDto(x.Id, x.Name, x.EndpointUrl, x.UseSecurity, x.Username, x.IsEnabled)).ToListAsync(ct);

    [HttpPost("opc-servers")]
    public async Task<ActionResult<OpcServerDto>> CreateOpcServer(SaveOpcServer request, CancellationToken ct)
    {
        if (!Uri.TryCreate(request.EndpointUrl, UriKind.Absolute, out var uri) || uri.Scheme != "opc.tcp") return BadRequest("EndpointUrl debe ser una URL opc.tcp válida.");
        var normalizedName = request.Name.Trim(); var normalizedEndpoint = request.EndpointUrl.Trim().TrimEnd('/');
        if (await db.OpcServers.AnyAsync(x => x.Name == normalizedName || x.EndpointUrl == normalizedEndpoint, ct)) return Conflict("Ya existe un servidor OPC con el mismo nombre o endpoint.");
        var item = new OpcServer { Name = normalizedName, EndpointUrl = normalizedEndpoint, UseSecurity = request.UseSecurity, Username = string.IsNullOrWhiteSpace(request.Username) ? null : request.Username.Trim(), IsEnabled = request.IsEnabled };
        db.Add(item); await db.SaveChangesAsync(ct); return Ok(new OpcServerDto(item.Id, item.Name, item.EndpointUrl, item.UseSecurity, item.Username, item.IsEnabled));
    }

    [HttpPut("opc-servers/{id:guid}")]
    public async Task<ActionResult<OpcServerDto>> UpdateOpcServer(Guid id, SaveOpcServer request, CancellationToken ct)
    {
        var item = await db.OpcServers.FirstOrDefaultAsync(x => x.Id == id, ct); if (item is null) return NotFound();
        var normalizedName = request.Name.Trim(); var normalizedEndpoint = request.EndpointUrl.Trim().TrimEnd('/');
        if (await db.OpcServers.AnyAsync(x => x.Id != id && (x.Name == normalizedName || x.EndpointUrl == normalizedEndpoint), ct)) return Conflict("Ya existe otro servidor OPC con el mismo nombre o endpoint.");
        item.Name = normalizedName; item.EndpointUrl = normalizedEndpoint; item.UseSecurity = request.UseSecurity; item.Username = string.IsNullOrWhiteSpace(request.Username) ? null : request.Username.Trim(); item.IsEnabled = request.IsEnabled;
        await db.SaveChangesAsync(ct); return Ok(new OpcServerDto(item.Id, item.Name, item.EndpointUrl, item.UseSecurity, item.Username, item.IsEnabled));
    }

    [HttpDelete("opc-servers/{id:guid}")]
    public async Task<IActionResult> DeleteOpcServer(Guid id, CancellationToken ct) { var item = await db.OpcServers.FirstOrDefaultAsync(x => x.Id == id, ct); if (item is null) return NotFound(); if (await db.OpcTags.AnyAsync(x => x.OpcServerId == id, ct)) return Conflict("No se puede eliminar un servidor que tiene tags asociados."); db.Remove(item); await db.SaveChangesAsync(ct); return NoContent(); }

    [HttpPost("shifts")]
    public async Task<ActionResult<Shift>> CreateShift(SaveShift request, CancellationToken ct) { if (!TimeOnly.TryParse(request.StartTime, out var start) || !TimeOnly.TryParse(request.EndTime, out var end) || start == end) return BadRequest("Horario inválido; inicio y fin deben ser diferentes."); if (await HasShiftConflict(null, request.Name, start, end, request.IsActive, ct)) return Conflict("El nombre o el horario se superpone con otro turno activo."); var item = new Shift { Name = request.Name.Trim(), StartTime = start, EndTime = end, IsActive = request.IsActive, IsExtraordinary = request.IsExtraordinary }; db.Add(item); await db.SaveChangesAsync(ct); return Ok(item); }

    [HttpPut("shifts/{id:guid}")]
    public async Task<ActionResult<Shift>> UpdateShift(Guid id, SaveShift request, CancellationToken ct) { var item = await db.Shifts.FirstOrDefaultAsync(x => x.Id == id, ct); if (item is null) return NotFound(); if (!TimeOnly.TryParse(request.StartTime, out var start) || !TimeOnly.TryParse(request.EndTime, out var end) || start == end) return BadRequest("Horario inválido; inicio y fin deben ser diferentes."); if (await HasShiftConflict(id, request.Name, start, end, request.IsActive, ct)) return Conflict("El nombre o el horario se superpone con otro turno activo."); item.Name = request.Name.Trim(); item.StartTime = start; item.EndTime = end; item.IsActive = request.IsActive; item.IsExtraordinary = request.IsExtraordinary; await db.SaveChangesAsync(ct); return Ok(item); }

    [HttpDelete("shifts/{id:guid}")]
    public async Task<IActionResult> DeleteShift(Guid id, CancellationToken ct) { var item = await db.Shifts.FirstOrDefaultAsync(x => x.Id == id, ct); if (item is null) return NotFound(); var used = await db.ProductionEvents.AnyAsync(x => x.ShiftId == id, ct) || await db.GoodPieces.AnyAsync(x => x.ShiftId == id, ct) || await db.ScrapEvents.AnyAsync(x => x.ShiftId == id, ct) || await db.ReworkEvents.AnyAsync(x => x.ShiftId == id, ct) || await db.DowntimeEvents.AnyAsync(x => x.ShiftId == id, ct) || await db.TraceabilityEvents.AnyAsync(x => x.ShiftId == id, ct); if (used) return Conflict("No se puede eliminar el turno porque tiene historial de producción asociado."); db.Remove(item); await db.SaveChangesAsync(ct); return NoContent(); }

    [HttpGet("alert-rules")]
    public Task<List<AlertRule>> AlertRules(CancellationToken ct) => db.AlertRules.OrderBy(x => x.Name).ToListAsync(ct);

    [HttpPost("alert-rules")]
    public async Task<ActionResult<AlertRule>> CreateAlertRule(SaveAlertRule request, CancellationToken ct) { if (request.ThresholdPercent is < 0 or > 100) return BadRequest("ThresholdPercent debe estar entre 0 y 100."); var item = new AlertRule { Code = request.Code.Trim(), Name = request.Name.Trim(), Description = request.Description, ThresholdPercent = request.ThresholdPercent, MachineId = request.MachineId, IsEnabled = request.IsEnabled }; db.Add(item); await db.SaveChangesAsync(ct); return Ok(item); }

    [HttpPut("alert-rules/{id:guid}")]
    public async Task<ActionResult<AlertRule>> UpdateAlertRule(Guid id, SaveAlertRule request, CancellationToken ct) { var item = await db.AlertRules.FirstOrDefaultAsync(x => x.Id == id, ct); if (item is null) return NotFound(); if (request.ThresholdPercent is < 0 or > 100) return BadRequest("ThresholdPercent debe estar entre 0 y 100."); item.Code = request.Code.Trim(); item.Name = request.Name.Trim(); item.Description = request.Description; item.ThresholdPercent = request.ThresholdPercent; item.MachineId = request.MachineId; item.IsEnabled = request.IsEnabled; item.UpdatedAt = DateTimeOffset.UtcNow; await db.SaveChangesAsync(ct); return Ok(item); }

    [HttpDelete("alert-rules/{id:guid}")]
    public async Task<IActionResult> DeleteAlertRule(Guid id, CancellationToken ct) { var item = await db.AlertRules.FirstOrDefaultAsync(x => x.Id == id, ct); if (item is null) return NotFound(); db.Remove(item); await db.SaveChangesAsync(ct); return NoContent(); }

    [HttpGet("roles")]
    public Task<List<RoleDto>> Roles(CancellationToken ct) => db.Roles.OrderBy(x => x.Name).Select(x => new RoleDto(x.Id, x.Name)).ToListAsync(ct);

    [HttpPost("roles")]
    public async Task<ActionResult<RoleDto>> CreateRole(CreateRole request, CancellationToken ct) { var item = new Role { Name = request.Name.Trim() }; db.Add(item); await db.SaveChangesAsync(ct); return Ok(new RoleDto(item.Id, item.Name)); }

    [HttpDelete("roles/{id:guid}")]
    public async Task<IActionResult> DeleteRole(Guid id, CancellationToken ct) { var item = await db.Roles.FirstOrDefaultAsync(x => x.Id == id, ct); if (item is null) return NotFound(); if (await db.Users.AnyAsync(x => x.RoleId == id, ct)) return Conflict("No se puede eliminar el rol porque tiene usuarios asociados."); db.Remove(item); await db.SaveChangesAsync(ct); return NoContent(); }

    [HttpGet("users")]
    public Task<List<UserDto>> Users(CancellationToken ct) => db.Users.OrderBy(x => x.UserName).Select(x => new UserDto(x.Id, x.UserName, x.RoleId, x.Role != null ? x.Role.Name : "", x.IsActive, x.OperatorId)).ToListAsync(ct);

    [HttpPost("users")]
    public async Task<ActionResult<UserDto>> CreateUser(CreateUser request, CancellationToken ct) { if (!await db.Roles.AnyAsync(x => x.Id == request.RoleId, ct)) return BadRequest("RoleId no existe."); if (request.OperatorId.HasValue && !await db.Operators.AnyAsync(x => x.Id == request.OperatorId && x.IsActive, ct)) return BadRequest("OperatorId no existe o está inactivo."); if (request.Password.Length < 10) return BadRequest("La contraseña debe tener al menos 10 caracteres."); var normalized = request.UserName.Trim(); if (await db.Users.AnyAsync(x => x.UserName == normalized, ct)) return Conflict("El nombre de usuario ya existe."); var item = new User { UserName = normalized, PasswordHash = AuthPassword.Hash(request.Password), RoleId = request.RoleId, OperatorId = request.OperatorId, IsActive = request.IsActive }; db.Add(item); await db.SaveChangesAsync(ct); var roleName = await db.Roles.Where(x => x.Id == item.RoleId).Select(x => x.Name).SingleAsync(ct); return Ok(new UserDto(item.Id, item.UserName, item.RoleId, roleName, item.IsActive, item.OperatorId)); }

    [HttpDelete("users/{id:guid}")]
    public async Task<IActionResult> DeleteUser(Guid id, CancellationToken ct) { var item = await db.Users.FirstOrDefaultAsync(x => x.Id == id, ct); if (item is null) return NotFound(); var used = await db.OperationTransfers.AnyAsync(x => x.AuthorizedByUserId == id, ct) || await db.StationSkipEvents.AnyAsync(x => x.AuthorizedByUserId == id, ct) || await db.TraceabilityEvents.AnyAsync(x => x.AuthorizedByUserId == id, ct) || await db.Alerts.AnyAsync(x => x.AcknowledgedByUserId == id, ct); if (used) return Conflict("No se puede eliminar el usuario porque participa en la trazabilidad o autorización histórica."); db.Remove(item); await db.SaveChangesAsync(ct); return NoContent(); }

    private async Task<bool> HasShiftConflict(Guid? excludedId, string name, TimeOnly start, TimeOnly end, bool active, CancellationToken ct)
    {
        var shifts = await db.Shifts.Where(x => !excludedId.HasValue || x.Id != excludedId.Value).ToListAsync(ct);
        if (shifts.Any(x => x.Name == name.Trim())) return true;
        if (!active) return false;
        return shifts.Where(x => x.IsActive).Any(x => Overlaps(start, end, x.StartTime, x.EndTime));
    }
    private static bool Overlaps(TimeOnly firstStart, TimeOnly firstEnd, TimeOnly secondStart, TimeOnly secondEnd)
    {
        static IEnumerable<(int Start, int End)> Segments(TimeOnly start, TimeOnly end)
        {
            var s = start.Hour * 60 + start.Minute; var e = end.Hour * 60 + end.Minute;
            if (e > s) yield return (s, e); else { yield return (s, 1440); yield return (0, e); }
        }
        return Segments(firstStart, firstEnd).Any(a => Segments(secondStart, secondEnd).Any(b => a.Start < b.End && b.Start < a.End));
    }
}

public sealed record OpcServerDto(Guid Id, string Name, string EndpointUrl, bool UseSecurity, string? Username, bool IsEnabled);
public sealed record SaveOpcServer(string Name, string EndpointUrl, bool UseSecurity, string? Username, bool IsEnabled = true);
public sealed record SaveShift(string Name, string StartTime, string EndTime, bool IsActive = true, bool IsExtraordinary = false);
public sealed record SaveAlertRule(string Code, string Name, string? Description, decimal ThresholdPercent, Guid? MachineId, bool IsEnabled = true);
public sealed record RoleDto(Guid Id, string Name);
public sealed record CreateRole(string Name);
public sealed record UserDto(Guid Id, string UserName, Guid RoleId, string RoleName, bool IsActive, Guid? OperatorId);
public sealed record CreateUser(string UserName, string Password, Guid RoleId, bool IsActive = true, Guid? OperatorId = null);
public sealed record UpdateUser(string UserName, string? Password, Guid RoleId, bool IsActive = true, Guid? OperatorId = null);
