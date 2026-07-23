using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Procemmex.Api.Security;
using Procemmex.Infrastructure.Persistence;

namespace Procemmex.Api.Controllers;

[ApiController, Route("api/audit"), Authorize(Policy = AuthorizationPolicies.Administration)]
public sealed class AuditController(IndustrialDbContext db) : ControllerBase
{
    [HttpGet]
    public async Task<object> Get([FromQuery] DateTimeOffset? from, [FromQuery] DateTimeOffset? to, [FromQuery] string? user, [FromQuery] string? path, [FromQuery] int take = 200, CancellationToken ct = default)
    {
        var query = db.AuditLogs.AsNoTracking().AsQueryable();
        if (from.HasValue) query = query.Where(x => x.OccurredAt >= from);
        if (to.HasValue) query = query.Where(x => x.OccurredAt < to);
        if (!string.IsNullOrWhiteSpace(user)) query = query.Where(x => x.UserName.Contains(user));
        if (!string.IsNullOrWhiteSpace(path)) query = query.Where(x => x.Path.Contains(path));
        return await query.OrderByDescending(x => x.OccurredAt).Take(Math.Clamp(take, 1, 1000)).ToListAsync(ct);
    }
}
