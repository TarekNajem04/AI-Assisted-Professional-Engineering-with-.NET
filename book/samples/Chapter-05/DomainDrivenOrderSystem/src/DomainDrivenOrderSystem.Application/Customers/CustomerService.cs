using DomainDrivenOrderSystem.Application.Abstractions;
using DomainDrivenOrderSystem.Domain.Exceptions;
using DomainDrivenOrderSystem.Domain.Model;

namespace DomainDrivenOrderSystem.Application.Customers;

public sealed class CustomerService(ICustomerRepository customers, IClock clock) {
    private readonly ICustomerRepository _customers = customers;
    private readonly IClock _clock = clock;

    public async Task<CustomerResponse> CreateCustomerAsync(CreateCustomerRequest request, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        var customer = new Customer(Guid.NewGuid(), request.Name, request.Email, _clock.UtcNow);
        await _customers.AddAsync(customer, cancellationToken);
        return customer.ToResponse();
    }

    public async Task<CustomerResponse> GetCustomerAsync(Guid customerId, CancellationToken cancellationToken = default)
    {
        var customer = await GetRequiredAsync(customerId, cancellationToken);
        return customer.ToResponse();
    }

    public async Task<IReadOnlyList<CustomerResponse>> ListCustomersAsync(CancellationToken cancellationToken = default)
    {
        var customers = await _customers.ListAsync(cancellationToken);
        return [.. customers.Select(c => c.ToResponse())];
    }

    public async Task<CustomerResponse> DeactivateCustomerAsync(Guid customerId, CancellationToken cancellationToken = default)
    {
        var customer = await GetRequiredAsync(customerId, cancellationToken);
        customer.Deactivate();
        await _customers.SaveAsync(customer, cancellationToken);
        return customer.ToResponse();
    }

    public async Task<CustomerResponse> ActivateCustomerAsync(Guid customerId, CancellationToken cancellationToken = default)
    {
        var customer = await GetRequiredAsync(customerId, cancellationToken);
        customer.Activate();
        await _customers.SaveAsync(customer, cancellationToken);
        return customer.ToResponse();
    }

    private async Task<Customer> GetRequiredAsync(Guid customerId, CancellationToken cancellationToken)
    {
        if (customerId == Guid.Empty)
        {
            throw new DomainRuleException("Customer id is required.");
        }

        return await _customers.GetByIdAsync(customerId, cancellationToken)
            ?? throw new EntityNotFoundException("Customer", customerId.ToString());
    }
}
