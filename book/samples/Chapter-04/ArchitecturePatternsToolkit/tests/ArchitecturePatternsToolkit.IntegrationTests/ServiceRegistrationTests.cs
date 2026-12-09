// book/samples/Chapter-04/ArchitecturePatternsToolkit/tests/ArchitecturePatternsToolkit.IntegrationTests/ServiceRegistrationTests.cs
using ArchitecturePatternsToolkit.Api.Features.Orders;
using ArchitecturePatternsToolkit.Application.Features.Orders.GetOrderStatus;
using ArchitecturePatternsToolkit.Application.Features.Orders.PlaceOrder;
using ArchitecturePatternsToolkit.Infrastructure.DependencyInjection;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace ArchitecturePatternsToolkit.IntegrationTests;

/// <summary>
/// Proves the module composition is valid before the host starts: every
/// registration can be constructed and no captive scoped dependency exists.
/// </summary>
[TestClass]
public class ServiceRegistrationTests
{
    [TestMethod]
    public void InMemoryCompositionRoot_ResolvesUseCases()
    {
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["Persistence:Provider"] = "InMemory",
                ["Inventory:DefaultStock"] = "10"
            })
            .Build();

        var services = new ServiceCollection();
        services.AddLogging();
        services.AddInfrastructure(configuration);
        services.AddOrdersModule();

        using var provider = services.BuildServiceProvider(new ServiceProviderOptions
        {
            ValidateOnBuild = true,
            ValidateScopes = true
        });
        using var scope = provider.CreateScope();

        Assert.IsNotNull(scope.ServiceProvider.GetRequiredService<PlaceOrderUseCase>());
        Assert.IsNotNull(scope.ServiceProvider.GetRequiredService<GetOrderStatusUseCase>());
    }

    [TestMethod]
    public void SqlServerProfile_WithoutConnectionString_FailsFast()
    {
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["Persistence:Provider"] = "SqlServer"
            })
            .Build();

        var services = new ServiceCollection();

        Assert.ThrowsException<InvalidOperationException>(
            () => services.AddInfrastructure(configuration));
    }
}
