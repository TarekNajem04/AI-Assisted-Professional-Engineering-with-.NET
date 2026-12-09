// book/samples/Chapter-04/ArchitecturePatternsToolkit/src/ArchitecturePatternsToolkit.Infrastructure/DependencyInjection/InfrastructureServiceExtensions.cs
using ArchitecturePatternsToolkit.Application.Interfaces;
using ArchitecturePatternsToolkit.Domain.Interfaces;
using ArchitecturePatternsToolkit.Infrastructure.Inventory;
using ArchitecturePatternsToolkit.Infrastructure.Messaging;
using ArchitecturePatternsToolkit.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace ArchitecturePatternsToolkit.Infrastructure.DependencyInjection;

/// <summary>
/// Module-level DI registration for Infrastructure concerns.
/// The default profile is in-memory; SqlServer is opt-in through configuration.
/// </summary>
public static class InfrastructureServiceExtensions
{
    public static IServiceCollection AddInfrastructure(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(configuration);

        var provider = configuration["Persistence:Provider"] ?? "InMemory";

        if (string.Equals(provider, "SqlServer", StringComparison.OrdinalIgnoreCase))
        {
            AddSqlServerPersistence(services, configuration);
        }
        else if (string.Equals(provider, "InMemory", StringComparison.OrdinalIgnoreCase))
        {
            AddInMemoryPersistence(services);
        }
        else
        {
            throw new InvalidOperationException(
                $"Unsupported Persistence:Provider '{provider}'. Use 'InMemory' or 'SqlServer'.");
        }

        var defaultStock = int.TryParse(configuration["Inventory:DefaultStock"], out var parsedStock)
            ? parsedStock
            : 100;

        services.AddSingleton<IInventoryService>(_ => new InMemoryInventoryService(defaultStock));
        services.AddSingleton<IEventPublisher, InMemoryEventPublisher>();

        return services;
    }

    /// <summary>
    /// Creates the sample schema for the opt-in SqlServer profile. The default
    /// in-memory profile needs no initialization.
    /// </summary>
    public static async Task InitializeInfrastructureAsync(
        this IServiceProvider services,
        IConfiguration configuration)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(configuration);

        var provider = configuration["Persistence:Provider"] ?? "InMemory";
        if (!string.Equals(provider, "SqlServer", StringComparison.OrdinalIgnoreCase))
            return;

        using var scope = services.CreateScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        await dbContext.Database.EnsureCreatedAsync();
    }

    private static void AddInMemoryPersistence(IServiceCollection services)
    {
        services.AddSingleton<InMemoryOrderStore>();
        services.AddScoped<InMemoryPersistenceSession>();
        services.AddScoped<IOrderRepository, InMemoryOrderRepository>();
        services.AddScoped<IUnitOfWork, InMemoryUnitOfWork>();
    }

    private static void AddSqlServerPersistence(
        IServiceCollection services,
        IConfiguration configuration)
    {
        var connectionString = configuration.GetConnectionString("DefaultConnection");
        if (string.IsNullOrWhiteSpace(connectionString))
        {
            throw new InvalidOperationException(
                "ConnectionStrings:DefaultConnection is required when Persistence:Provider is SqlServer.");
        }

        services.AddDbContext<AppDbContext>(options => options.UseSqlServer(connectionString));
        services.AddScoped<IOrderRepository, EfCoreOrderRepository>();
        services.AddScoped<IUnitOfWork>(sp => sp.GetRequiredService<AppDbContext>());
    }
}
