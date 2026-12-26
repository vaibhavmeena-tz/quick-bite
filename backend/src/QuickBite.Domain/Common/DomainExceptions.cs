namespace QuickBite.Domain.Common;

/// <summary>
/// The domain said no. These are expected outcomes, not bugs.
/// The domain does not know about HTTP; the Api project decides which status code each one becomes.
/// </summary>
public abstract class DomainException(string message) : Exception(message);

/// <summary>The thing asked for does not exist (404).</summary>
public sealed class NotFoundException(string what, int id) : DomainException($"{what} {id} was not found.");

/// <summary>The request clashes with the current state (409).</summary>
public sealed class ConflictException(string message) : DomainException(message);

/// <summary>The request is well formed, but a business rule blocks it (422).</summary>
public sealed class BusinessRuleException(string message, IReadOnlyList<string>? problems = null) : DomainException(message)
{
    /// <summary>One line per problem, so the caller can see all of them at once.</summary>
    public IReadOnlyList<string> Problems { get; } = problems ?? [];
}
