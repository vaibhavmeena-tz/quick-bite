namespace QuickBite.Application.Restaurants;

/// <summary>
/// Reads. They go straight from the database to a response, without loading entities,
/// because showing data needs no business rules.
/// </summary>
public interface IRestaurantQueries
{
    /// <exception cref="Domain.Common.NotFoundException">The restaurant does not exist.</exception>
    Task<RestaurantDetailsResponse> GetAsync(int id, CancellationToken ct);
}
