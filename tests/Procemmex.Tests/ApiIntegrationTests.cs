using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Logging;
using Procemmex.Infrastructure.Persistence;

namespace Procemmex.Tests;

public sealed class ApiIntegrationTests : IClassFixture<IndustrialApiFactory>
{
    private readonly HttpClient _client;
    private readonly IndustrialApiFactory _factory;
    private static readonly SemaphoreSlim AuthenticationLock = new(1, 1);
    public ApiIntegrationTests(IndustrialApiFactory factory) { _factory = factory; _client = factory.CreateClient(); }
    [Fact] public async Task AreasEndpointKeepsExistingContract() { await AuthenticateAsync(); var response = await _client.GetAsync("/api/areas"); Assert.Equal(HttpStatusCode.OK, response.StatusCode); var content = await response.Content.ReadAsStringAsync(); Assert.Contains("Láser", content); }
    [Fact] public async Task StationsEndpointIsAvailable() { await AuthenticateAsync(); var response = await _client.GetAsync("/api/stations"); Assert.Equal(HttpStatusCode.OK, response.StatusCode); }
    [Fact] public async Task ProtectedEndpointRejectsAnonymousRequests() { using var anonymous = _factory.CreateClient(); var response = await anonymous.GetAsync("/api/areas"); Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode); }

    private async Task AuthenticateAsync()
    {
        await AuthenticationLock.WaitAsync();
        try
        {
            var response = await _client.PostAsJsonAsync("/api/auth/bootstrap", new { userName = "test-admin", password = "Testing-Only-Password-2026" });
            if (response.StatusCode == HttpStatusCode.Conflict) response = await _client.PostAsJsonAsync("/api/auth/login", new { userName = "test-admin", password = "Testing-Only-Password-2026" });
            response.EnsureSuccessStatusCode();
            using var json = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
            _client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", json.RootElement.GetProperty("token").GetString());
        }
        finally { AuthenticationLock.Release(); }
    }
}
public sealed class IndustrialApiFactory : WebApplicationFactory<Program>
{
    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.ConfigureLogging(logging => logging.ClearProviders());
        builder.ConfigureAppConfiguration((_, config) => config.AddInMemoryCollection(new Dictionary<string, string?> { ["Database:ApplyMigrationsOnStartup"] = "false" }));
        builder.ConfigureServices(services => { services.RemoveAll<DbContextOptions<IndustrialDbContext>>(); services.RemoveAll<IndustrialDbContext>(); services.AddDbContext<IndustrialDbContext>(x => x.UseInMemoryDatabase("api-tests")); using var scope = services.BuildServiceProvider().CreateScope(); scope.ServiceProvider.GetRequiredService<IndustrialDbContext>().Database.EnsureCreated(); });
    }
}
