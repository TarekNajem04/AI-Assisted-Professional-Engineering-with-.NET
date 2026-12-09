// book/samples/Chapter-04/ArchitecturePatternsToolkit/src/ArchitecturePatternsToolkit.Api/Features/Orders/OrdersModule.cs
using ArchitecturePatternsToolkit.Application.Features.Orders.GetOrderStatus;
using ArchitecturePatternsToolkit.Application.Features.Orders.PlaceOrder;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;

namespace ArchitecturePatternsToolkit.Api.Features.Orders;

/// <summary>
/// Feature module for the Orders slice. It owns both its service registrations
/// and its endpoint mappings so the host composes modules, not individual types.
/// </summary>
public static class OrdersModule
{
    public static IServiceCollection AddOrdersModule(this IServiceCollection services)
    {
        services.AddScoped<PlaceOrderUseCase>();
        services.AddScoped<GetOrderStatusUseCase>();

        return services;
    }

    public static IEndpointRouteBuilder MapOrdersModule(this IEndpointRouteBuilder endpoints)
    {
        endpoints.MapOrderEndpoints();

        return endpoints;
    }
}
