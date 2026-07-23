using Microsoft.AspNetCore.SignalR;
using Procemmex.Application;

namespace Procemmex.Api;

public sealed class ProductionHub : Hub { }
public sealed class SignalRNotifier(IHubContext<ProductionHub> hub) : IRealtimeNotifier { public Task SendAsync(string eventName, object payload, CancellationToken ct = default) => hub.Clients.All.SendAsync(eventName, payload, ct); }
