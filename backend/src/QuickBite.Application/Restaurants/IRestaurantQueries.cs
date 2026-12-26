using QuickBite.Application.Common;

namespace QuickBite.Application.Restaurants;

/// <summary>
/// Reads. They go straight from the database to a response, without loading entities,
/// because showing data needs no business rules.
/// </summary>
public interface IRestaurantQueries
{
    Task<PagedResult<RestaurantResponse>> BrowseAsync(BrowseRestaurantsQuery query, CancellationToken ct);

    /// <exception cref="Domain.Common.NotFoundException">The restaurant does not exist.</exception>
    Task<RestaurantDetailsResponse> GetAsync(int id, CancellationToken ct);
}
