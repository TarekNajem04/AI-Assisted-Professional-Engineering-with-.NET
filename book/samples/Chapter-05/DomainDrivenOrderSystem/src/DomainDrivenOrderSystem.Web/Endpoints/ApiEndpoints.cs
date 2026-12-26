using DomainDrivenOrderSystem.Application.Customers;
using DomainDrivenOrderSystem.Application.Orders;

namespace DomainDrivenOrderSystem.Web.Endpoints;

public static class ApiEndpoints
{
    public static IEndpointRouteBuilder MapOrderSystemApi(this IEndpointRouteBuilder app)
    {
        var api = app.MapGroup("/api");

        var customers = api.MapGroup("/customers");
        customers.MapPost("/", async (CreateCustomerRequest request, CustomerService service, CancellationToken ct) =>
        {
            var created = await service.CreateCustomerAsync(request, ct);
            return Results.Created($"/api/customers/{created.Id}", created);
        });
        customers.MapGet("/", async (CustomerService service, CancellationToken ct) => Results.Ok(await service.ListCustomersAsync(ct)));
        customers.MapGet("/{id:guid}", async (Guid id, CustomerService service, CancellationToken ct) => Results.Ok(await service.GetCustomerAsync(id, ct)));
        customers.MapPost("/{id:guid}/deactivate", async (Guid id, CustomerService service, CancellationToken ct) => Results.Ok(await service.DeactivateCustomerAsync(id, ct)));
        customers.MapPost("/{id:guid}/activate", async (Guid id, CustomerService service, CancellationToken ct) => Results.Ok(await service.ActivateCustomerAsync(id, ct)));
        customers.MapGet("/{id:guid}/orders", async (Guid id, OrderService service, CancellationToken ct) => Results.Ok(await service.GetOrdersForCustomerAsync(id, ct)));

        var orders = api.MapGroup("/orders");
        orders.MapPost("/", async (CreateOrderRequest request, OrderService service, CancellationToken ct) =>
        {
            var created = await service.CreateOrderAsync(request, ct);
            return Results.Created($"/api/orders/{created.OrderId}", created);
        });
        orders.MapGet("/{id:guid}", async (Guid id, OrderService service, CancellationToken ct) => Results.Ok(await service.GetOrderAsync(id, ct)));
        orders.MapPost("/{id:guid}/items", async (Guid id, AddOrderItemRequest request, OrderService service, CancellationToken ct) => Results.Ok(await service.AddItemAsync(id, request, ct)));
        orders.MapPost("/{id:guid}/place", async (Guid id, OrderService service, CancellationToken ct) => Results.Ok(await service.PlaceOrderAsync(id, ct)));
        orders.MapPost("/{id:guid}/ship", async (Guid id, OrderService service, CancellationToken ct) => Results.Ok(await service.ShipOrderAsync(id, ct)));
        orders.MapPost("/{id:guid}/complete", async (Guid id, OrderService service, CancellationToken ct) => Results.Ok(await service.CompleteOrderAsync(id, ct)));
        orders.MapPost("/{id:guid}/cancel", async (Guid id, OrderService service, CancellationToken ct) => Results.Ok(await service.CancelOrderAsync(id, ct)));

        return app;
    }
}
