using Procemmex.Application;
using Procemmex.Domain;

namespace Procemmex.Infrastructure.Persistence;

public sealed class ShiftResolver(IIndustrialData db, TimeProvider timeProvider) : IShiftResolver
{
    public Task<Shift?> ResolveAsync(DateTimeOffset occurredAt, CancellationToken ct = default)
    {
        var local = TimeZoneInfo.ConvertTime(occurredAt, timeProvider.LocalTimeZone).TimeOfDay; var time = TimeOnly.FromTimeSpan(local);
        var shift = db.Shifts.Where(x => x.IsActive).AsEnumerable().FirstOrDefault(x => x.StartTime <= x.EndTime ? time >= x.StartTime && time < x.EndTime : time >= x.StartTime || time < x.EndTime); return Task.FromResult(shift);
    }
}
public sealed class SystemClock : IClock { public DateTimeOffset UtcNow => DateTimeOffset.UtcNow; }
