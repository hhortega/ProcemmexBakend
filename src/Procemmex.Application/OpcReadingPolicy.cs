using System.Collections.Concurrent;

namespace Procemmex.Application;

public sealed class OpcCounterDeltaTracker(int maximumDelta = 1000, long rolloverValue = 32000, long rolloverUpperThreshold = 31900, long rolloverLowerThreshold = 100)
{
    private readonly ConcurrentDictionary<Guid, long> _last = new();
    private readonly ConcurrentDictionary<Guid, object> _locks = new();
    public void Seed(Guid tagId, long value) => _last.TryAdd(tagId, value);
    public bool TryGetDelta(Guid tagId, long current, out int delta)
    {
        lock (_locks.GetOrAdd(tagId, _ => new object()))
        {
            delta = 0;
            if (!_last.TryGetValue(tagId, out var previous)) { _last[tagId] = current; return false; }
            _last[tagId] = current;
            var difference = current >= previous
                ? current - previous
                : previous >= rolloverUpperThreshold && previous <= rolloverValue && current >= 0 && current <= rolloverLowerThreshold
                    ? rolloverValue - previous + current
                    : 0;
            if (difference <= 0 || difference > maximumDelta) return false;
            delta = checked((int)difference);
            return true;
        }
    }
}
public static class OpcReadingPolicy { public static bool CanAffectProduction(bool isGoodQuality) => isGoodQuality; }
