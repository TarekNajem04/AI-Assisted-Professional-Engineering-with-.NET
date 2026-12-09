// book/samples/Chapter-04/ArchitecturePatternsToolkit/src/ArchitecturePatternsToolkit.Api/Features/Orders/OrderEndpoints.cs
using ArchitecturePatternsToolkit.Application.Features.Orders.Contracts;
using ArchitecturePatternsToolkit.Application.Features.Orders.GetOrderStatus;
using ArchitecturePatternsToolkit.Application.Features.Orders.PlaceOrder;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;

namespace ArchitecturePatternsToolkit.Api.Features.Orders;

/// <summary>
/// Minimal API endpoints for Order operations. Validation and error translation
/// live in the use cases and the global exception handler.
/// </summary>
public static class OrderEndpoints
{
    public static IEndpointRouteBuilder MapOrderEndpoints(this IEndpointRouteBuilder endpoints)
    {
        endpoints.MapGet("/orders/{id:guid}", async (
            Guid id,
            GetOrderStatusUseCase useCase,
            CancellationToken cancellationToken) =>
        {
            var result = await useCase.ExecuteAsync(id, cancellationToken);
            return result is not null
                ? Results.Ok(result)
                : Results.NotFound();
        })
        .WithName("GetOrderStatus")
        .WithTags("Orders");

        endpoints.MapPost("/orders", async (
            PlaceOrderRequest request,
            PlaceOrderUseCase useCase,
            CancellationToken cancellationToken) =>
        {
            var orderId = await useCase.ExecuteAsync(request, cancellationToken);
            return Results.Created($"/orders/{orderId}", new { OrderId = orderId });
        })
        .WithName("PlaceOrder")
        .WithTags("Orders");

        return endpoints;
    }
}
