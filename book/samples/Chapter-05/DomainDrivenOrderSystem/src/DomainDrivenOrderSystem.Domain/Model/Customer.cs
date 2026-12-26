using DomainDrivenOrderSystem.Domain.Exceptions;

namespace DomainDrivenOrderSystem.Domain.Model;

public sealed class Customer
{
    public Guid Id { get; }
    public string Name { get; }
    public string Email { get; }
    public bool IsActive { get; private set; }
    public DateTimeOffset CreatedAt { get; }

    public Customer(Guid id, string name, string email, DateTimeOffset createdAt, bool isActive = true)
    {
        if (id == Guid.Empty)
        {
            throw new DomainRuleException("Customer id must not be empty.");
        }

        if (string.IsNullOrWhiteSpace(name))
        {
            throw new DomainRuleException("Customer name is required.");
        }

        if (string.IsNullOrWhiteSpace(email) || !email.Contains('@', StringComparison.Ordinal))
        {
            throw new DomainRuleException("A valid customer email is required.");
        }

        Id = id;
        Name = name.Trim();
        Email = email.Trim();
        CreatedAt = createdAt;
        IsActive = isActive;
    }

    public void Deactivate()
    {
        if (!IsActive)
        {
            return;
        }

        IsActive = false;
    }

    public void Activate()
    {
        if (IsActive)
        {
            return;
        }

        IsActive = true;
    }
}
