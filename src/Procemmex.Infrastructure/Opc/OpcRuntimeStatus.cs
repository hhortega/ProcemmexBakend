using System.Collections.Concurrent;

namespace Procemmex.Infrastructure.Opc;

public sealed record OpcTagRuntimeSnapshot(
    Guid TagId,
    bool Connected,
    bool IsGoodQuality,
    DateTimeOffset? LastValueAt);

public sealed class OpcRuntimeStatus
{
    private readonly ConcurrentDictionary<Guid, OpcTagRuntimeSnapshot> _tags = new();

    public void RecordValue(Guid tagId, bool isGoodQuality, DateTimeOffset receivedAt) =>
        _tags[tagId] = new OpcTagRuntimeSnapshot(tagId, true, isGoodQuality, receivedAt);

    public void MarkDisconnected(IEnumerable<Guid> tagIds)
    {
        foreach (var tagId in tagIds)
        {
            _tags.AddOrUpdate(
                tagId,
                static id => new OpcTagRuntimeSnapshot(id, false, false, null),
                static (_, current) => current with { Connected = false });
        }
    }

    public IReadOnlyCollection<OpcTagRuntimeSnapshot> Snapshot() => _tags.Values.ToArray();
}
