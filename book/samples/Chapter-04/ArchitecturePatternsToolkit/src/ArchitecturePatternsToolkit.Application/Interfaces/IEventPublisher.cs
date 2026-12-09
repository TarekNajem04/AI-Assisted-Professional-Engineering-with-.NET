// book/samples/Chapter-04/ArchitecturePatterns/src/ArchitecturePatternsToolkit.Application/Interfaces/IEventPublisher.cs
namespace ArchitecturePatternsToolkit.Application.Interfaces;

/// <summary>
/// Domain event publishing abstraction. Decouples the use case from the messaging infrastructure.
/// </summary>
public interface IEventPublisher
{
    Task PublishAsync<T>(T domainEvent, CancellationToken cancellationToken = default) where T : class;
}
