// book/samples/Chapter-04/ArchitecturePatterns/src/ArchitecturePatternsToolkit.Domain/Interfaces/IOrderRepository.cs
using ArchitecturePatternsToolkit.Domain.Entities;

namespace ArchitecturePatternsToolkit.Domain.Interfaces;

/// <summary>
/// Repository abstraction for Order persistence. The Domain defines the contract;
/// Infrastructure provides the implementation.
/// </summary>
public interface IOrderRepository
{
    Task<Order?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);
    Task AddAsync(Order order, CancellationToken cancellationToken = default);
}
