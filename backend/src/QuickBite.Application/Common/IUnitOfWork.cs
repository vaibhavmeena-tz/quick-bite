namespace QuickBite.Application.Common;

/// <summary>Saves everything a use case changed, in one transaction.</summary>
public interface IUnitOfWork
{
    Task SaveChangesAsync(CancellationToken ct);
}
