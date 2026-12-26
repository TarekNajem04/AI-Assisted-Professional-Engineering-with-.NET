using DomainDrivenOrderSystem.Domain.Model;

namespace DomainDrivenOrderSystem.Application.Customers;

public sealed record CreateCustomerRequest(string Name, string Email);
public sealed record CustomerResponse(Guid Id, string Name, string Email, bool IsActive, DateTimeOffset CreatedAt);

public static class CustomerMapping
{
    public static CustomerResponse ToResponse(this Customer customer)
        => new(customer.Id, customer.Name, customer.Email, customer.IsActive, customer.CreatedAt);
}
