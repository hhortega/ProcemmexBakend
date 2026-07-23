using Procemmex.Application;
using Procemmex.Infrastructure;
using Procemmex.Worker;

var builder = Host.CreateApplicationBuilder(args);
builder.Services.AddIndustrialInfrastructure(builder.Configuration);
builder.Services.AddHttpClient("internal-api", x => x.BaseAddress = new Uri(builder.Configuration["Api:BaseUrl"] ?? "https://localhost:7043"));
builder.Services.AddSingleton<IRealtimeNotifier, ApiRealtimeNotifier>();
builder.Services.AddHostedService<OpcWorker>();
builder.Services.AddHostedService<WorkerHeartbeatService>();
await builder.Build().RunAsync();
