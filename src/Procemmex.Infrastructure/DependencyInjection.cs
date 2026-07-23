using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Procemmex.Application;
using Procemmex.Infrastructure.Erp;
using Procemmex.Infrastructure.Opc;
using Procemmex.Infrastructure.Persistence;

namespace Procemmex.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddIndustrialInfrastructure(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddDbContext<IndustrialDbContext>(o => o.UseSqlServer(configuration.GetConnectionString("IndustrialDatabase"), sql => sql.EnableRetryOnFailure()));
        services.Configure<OpcUaOptions>(configuration.GetSection(OpcUaOptions.SectionName));
        services.AddSingleton<OpcCounterDeltaTracker>();
        services.AddSingleton<OpcRuntimeStatus>();
        services.AddScoped<IIndustrialData>(x => x.GetRequiredService<IndustrialDbContext>()); services.AddScoped<IShiftResolver, ShiftResolver>(); services.AddSingleton<IClock, SystemClock>(); services.AddSingleton(TimeProvider.System);
        services.AddScoped<ProductionService>(); services.AddScoped<RouteProductionService>(); services.AddScoped<ReportingService>(); services.AddScoped<ErpImportService>(); services.AddScoped<IErpOrderImporter, CsvErpOrderImporter>(); services.AddScoped<IErpOrderImporter, XlsxErpOrderImporter>(); services.AddScoped<IErpOrderImporter, ApiErpOrderImporter>(); services.AddScoped<IErpOrderImporter, SqlErpOrderImporter>(); services.AddHttpClient("erp"); services.AddSingleton<IOpcMonitoringService, KepwareOpcMonitoringService>(); return services;
    }
}
