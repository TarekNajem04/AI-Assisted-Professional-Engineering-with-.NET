// book/samples/Chapter-04/ArchitecturePatterns/src/ArchitecturePatternsToolkit.Application/Interfaces/IUnitOfWork.cs
namespace ArchitecturePatternsToolkit.Application.Interfaces;

/// <summary>
/// Transaction boundary abstraction. Commits all changes in the current scope.
/// </summary>
public interface IUnitOfWork
{
    Task SaveChangesAsync(CancellationToken cancellationToken = default);
}
