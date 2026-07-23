using System.Text.Json.Serialization;
using System.Text;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.IdentityModel.Tokens;
using Microsoft.EntityFrameworkCore;
using Procemmex.Api;
using Procemmex.Api.Security;
using Procemmex.Application;
using Procemmex.Infrastructure;
using Procemmex.Infrastructure.Persistence;

var builder = WebApplication.CreateBuilder(args);
builder.Services.AddIndustrialInfrastructure(builder.Configuration);
builder.Services.AddScoped<IRealtimeNotifier, SignalRNotifier>();
builder.Services.AddSingleton<WorkerHeartbeatState>();
builder.Services.AddSignalR();
builder.Services.AddControllers().AddJsonOptions(x => x.JsonSerializerOptions.ReferenceHandler = ReferenceHandler.IgnoreCycles);
builder.Services.AddEndpointsApiExplorer(); builder.Services.AddSwaggerGen(); builder.Services.AddHealthChecks();
var jwt = builder.Configuration.GetSection("Jwt");
var jwtKey = jwt["Key"] ?? throw new InvalidOperationException("Jwt:Key no está configurada.");
if (Encoding.UTF8.GetByteCount(jwtKey) < 32) throw new InvalidOperationException("Jwt:Key debe tener al menos 32 bytes.");
builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme).AddJwtBearer(options =>
{
    options.TokenValidationParameters = new TokenValidationParameters { ValidateIssuer = true, ValidateAudience = true, ValidateLifetime = true, ValidateIssuerSigningKey = true, ValidIssuer = jwt["Issuer"], ValidAudience = jwt["Audience"], IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtKey)), ClockSkew = TimeSpan.FromSeconds(30) };
    options.Events = new JwtBearerEvents { OnMessageReceived = context => { var token = context.Request.Query["access_token"]; if (!string.IsNullOrEmpty(token) && context.HttpContext.Request.Path.StartsWithSegments("/hubs/production")) context.Token = token; return Task.CompletedTask; } };
});
builder.Services.AddAuthorization(options => { options.FallbackPolicy = new AuthorizationPolicyBuilder().RequireAuthenticatedUser().Build(); options.AddIndustrialPolicies(); });
builder.Services.AddCors(o => o.AddPolicy("Frontend", p => p.WithOrigins(builder.Configuration.GetSection("Cors:Origins").Get<string[]>() ?? ["http://localhost:5173"]).AllowAnyHeader().AllowAnyMethod().AllowCredentials()));
var app = builder.Build();
app.UseMiddleware<ErrorHandlingMiddleware>();
if (app.Environment.IsDevelopment()) { app.UseSwagger(); app.UseSwaggerUI(); }
if (!app.Environment.IsDevelopment()) app.UseHttpsRedirection();
app.UseCors("Frontend"); app.UseAuthentication(); app.UseMiddleware<AuditMiddleware>(); app.UseAuthorization(); app.MapControllers(); app.MapHub<ProductionHub>("/hubs/production"); app.MapHealthChecks("/health").AllowAnonymous();
if (app.Configuration.GetValue("Database:ApplyMigrationsOnStartup", true)) { using var scope = app.Services.CreateScope(); await scope.ServiceProvider.GetRequiredService<IndustrialDbContext>().Database.MigrateAsync(); await scope.ServiceProvider.GetRequiredService<ProductionService>().ReconcileScrapReplacementsAsync(CancellationToken.None); }
app.Run();
public partial class Program;
