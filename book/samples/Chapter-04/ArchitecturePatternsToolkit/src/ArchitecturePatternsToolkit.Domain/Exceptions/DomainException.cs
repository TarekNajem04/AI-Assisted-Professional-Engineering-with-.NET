// book/samples/Chapter-04/ArchitecturePatternsToolkit/src/ArchitecturePatternsToolkit.Domain/Exceptions/DomainException.cs
namespace ArchitecturePatternsToolkit.Domain.Exceptions;

/// <summary>
/// Raised when a domain invariant is violated. The Domain layer owns this
/// exception; outer layers translate it into transport-specific responses.
/// </summary>
public sealed class DomainException(string message) : Exception(message);
