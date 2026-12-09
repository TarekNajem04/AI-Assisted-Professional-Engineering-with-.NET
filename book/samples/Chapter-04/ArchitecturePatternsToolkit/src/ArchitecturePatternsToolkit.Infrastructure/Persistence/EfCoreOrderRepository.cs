// book/samples/Chapter-04/ArchitecturePatternsToolkit/src/ArchitecturePatternsToolkit.Infrastructure/Persistence/EfCoreOrderRepository.cs
using ArchitecturePatternsToolkit.Domain.Entities;
using ArchitecturePatternsToolkit.Domain.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace ArchitecturePatternsToolkit.Infrastructure.Persistence;

/// <summary>
/// EF Core adapter implementing the IOrderRepository port defined by the Domain.
/// Order lines are eagerly loaded so status queries report the real total.
/// </summary>
public sealed class EfCoreOrderRepository(AppDbContext dbContext) : IOrderRepository
{
    public async Task<Order?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        return await dbContext.Orders
            .Include(order => order.Items)
            .FirstOrDefaultAsync(order => order.Id == id, cancellationToken);
    }

    public async Task AddAsync(Order order, CancellationToken cancellationToken = default)
    {
        await dbContext.Orders.AddAsync(order, cancellationToken);
    }
}
