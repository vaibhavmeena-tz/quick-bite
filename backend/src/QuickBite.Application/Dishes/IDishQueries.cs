using QuickBite.Application.Common;

namespace QuickBite.Application.Dishes;

public interface IDishQueries
{
    /// <exception cref="Domain.Common.NotFoundException">The restaurant does not exist.</exception>
    Task<PagedResult<DishResponse>> BrowseMenuAsync(int restaurantId, BrowseMenuQuery query, CancellationToken ct);
}
