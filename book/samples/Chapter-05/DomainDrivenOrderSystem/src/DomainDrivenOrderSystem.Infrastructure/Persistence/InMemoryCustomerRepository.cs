using System.Collections.Concurrent;
using DomainDrivenOrderSystem.Application.Abstractions;
using DomainDrivenOrderSystem.Domain.Model;

namespace DomainDrivenOrderSystem.Infrastructure.Persistence;

public sealed class InMemoryCustomerRepository : ICustomerRepository {
    private readonly ConcurrentDictionary<Guid, Customer> _store = new();

    public Task<Customer?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default) {
        _store.TryGetValue(id, out var customer);
        return Task.FromResult(customer);
    }

    public Task<IReadOnlyList<Customer>> ListAsync(CancellationToken cancellationToken = default) {
        IReadOnlyList<Customer> customers = [.. _store.Values.OrderBy(c => c.CreatedAt)];
        return Task.FromResult(customers);
    }

    public Task AddAsync(Customer customer, CancellationToken cancellationToken = default) =>
        !_store.TryAdd(customer.Id, customer)
            ? throw new InvalidOperationException($"Customer '{customer.Id}' already exists.")
            : Task.CompletedTask;

    public Task SaveAsync(Customer customer, CancellationToken cancellationToken = default) {
        _store[customer.Id] = customer;
        return Task.CompletedTask;
    }
}
