namespace DomainDrivenOrderSystem.Domain.Model;

public enum OrderStatus
{
    Draft = 0,
    Placed = 1,
    Shipped = 2,
    Completed = 3,
    Cancelled = 4
}
