using JabalClear.Data.EF;
using JabalClear.Data.Repositories;
using JabalClear.Data.Seeding;
using JabalClear.Services.Services;
using JabalClear.Services.Services.Interfaces;
using JabalClear.Services.EmailService;
using JabalClear.Services.Repositories.Interfaces;
using JabalClear.Services.Repositories.Services;
using JabalClear.Shared.Models;
using Microsoft.AspNetCore.Builder;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace JabalClear.Services.Extensions;

public static class ServiceCollectionExtensions
{
    public static IServiceCollection AddJabalClearServices(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        services.Configure<AiSettings>(configuration.GetSection(AiSettings.SectionName));
        services.AddSingleton<IAiRuntimeService, AiRuntimeService>();
        services.AddMemoryCache();
        services.Configure<SmtpOptions>(configuration.GetSection("Smtp"));
        services.AddScoped(typeof(IGenericRepository<>), typeof(GenericRepository<>));
        services.AddScoped<IEmailService, EmailService.EmailService>();
        services.AddScoped<ITariffRepository, TariffRepository>();
        services.AddScoped<IParseDocumentVisionTool, ParseDocumentVisionTool>();
        services.AddScoped<ISplitBundledItemsTool, SplitBundledItemsTool>();
        services.AddScoped<IReconcileQuantitiesTool, ReconcileQuantitiesTool>();
        services.AddScoped<IVisionReconciliationAgent, VisionReconciliationAgent>();
        services.AddScoped<IDualTariffComplianceAgent, DualTariffComplianceAgent>();
        services.AddScoped<ISupplierRemediationAgent, SupplierRemediationAgent>();
        services.AddScoped<IAgentOrchestrator, AgentOrchestrator>();
        services.AddScoped<IDemoPacketGenerator, DemoPacketGenerator>();
        services.AddScoped<IGoldenDemoSeeder, GoldenDemoSeeder>();

        var connectionString = configuration.GetConnectionString("DefaultConnection");
        if (!string.IsNullOrWhiteSpace(connectionString))
        {
            services.AddDbContext<AppDbContext>(options =>
                options.UseNpgsql(connectionString));
        }

        return services;
    }

    public static async Task InitializeJabalClearDatabaseAsync(this WebApplication app)
    {
        var connectionString = app.Configuration.GetConnectionString("DefaultConnection");
        if (string.IsNullOrWhiteSpace(connectionString))
            return;

        await using var scope = app.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        await db.Database.MigrateAsync();
        await TariffSeeder.SeedAsync(db);
    }
}
