using System.Collections.Concurrent;
using DomainDrivenOrderSystem.Application.Abstractions;
using DomainDrivenOrderSystem.Domain.Model;

namespace DomainDrivenOrderSystem.Infrastructure.Persistence;

public sealed class InMemoryOrderRepository : IOrderRepository {
    private readonly ConcurrentDictionary<Guid, Order> _store = new();

    public Task<Order?> GetByIdAsync(OrderId id, CancellationToken cancellationToken = default) {
        _store.TryGetValue(id.Value, out var order);
        return Task.FromResult(order);
    }

    public Task<IReadOnlyList<Order>> ListByCustomerAsync(Guid customerId, CancellationToken cancellationToken = default) {
        IReadOnlyList<Order> orders = [.. _store.Values
            .Where(o => o.CustomerId == customerId)
            .OrderBy(o => o.CreatedAt)];
        return Task.FromResult(orders);
    }

    public Task AddAsync(Order order, CancellationToken cancellationToken = default) =>
        !_store.TryAdd(order.Id.Value, order)
            ? throw new InvalidOperationException($"Order '{order.Id}' already exists.")
            : Task.CompletedTask;

    public Task SaveAsync(Order order, CancellationToken cancellationToken = default) {
        _store[order.Id.Value] = order;
        return Task.CompletedTask;
    }
}
