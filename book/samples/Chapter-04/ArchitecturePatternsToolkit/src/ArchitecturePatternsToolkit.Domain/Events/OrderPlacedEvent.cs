// book/samples/Chapter-04/ArchitecturePatterns/src/ArchitecturePatternsToolkit.Domain/Events/OrderPlacedEvent.cs
namespace ArchitecturePatternsToolkit.Domain.Events;

/// <summary>
/// Domain event raised when an order is placed. Used for decoupled notifications.
/// </summary>
public sealed record OrderPlacedEvent(Guid OrderId, Guid CustomerId, DateTime OccurredAt);
