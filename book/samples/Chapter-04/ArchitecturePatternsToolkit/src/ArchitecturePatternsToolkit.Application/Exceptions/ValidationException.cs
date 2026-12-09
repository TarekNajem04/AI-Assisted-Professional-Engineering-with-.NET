// book/samples/Chapter-04/ArchitecturePatternsToolkit/src/ArchitecturePatternsToolkit.Application/Exceptions/ValidationException.cs
namespace ArchitecturePatternsToolkit.Application.Exceptions;

/// <summary>
/// Raised when an application use case receives a request that violates
/// an input contract (missing identifiers, empty collections, invalid values).
/// </summary>
public sealed class ValidationException(string message) : Exception(message);
