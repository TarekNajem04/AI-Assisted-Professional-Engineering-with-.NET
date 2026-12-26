namespace DomainDrivenOrderSystem.Domain.Exceptions;

public abstract class DomainException(string message) : Exception(message) { }

public sealed class DomainRuleException(string message) : DomainException(message) { }

public sealed class EntityNotFoundException(string entityName, string key) : DomainException($"{entityName} '{key}' was not found.") { }
