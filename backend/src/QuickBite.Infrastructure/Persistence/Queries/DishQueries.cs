using Microsoft.EntityFrameworkCore;
using QuickBite.Application.Common;
using QuickBite.Application.Dishes;
using QuickBite.Domain.Common;

namespace QuickBite.Infrastructure.Persistence.Queries;

internal sealed class DishQueries(QuickBiteDbContext db) : IDishQueries
{
    public async Task<PagedResult<DishResponse>> BrowseMenuAsync(int restaurantId, BrowseMenuQuery query, CancellationToken ct)
    {
        // Without this check a wrong ID would look like a restaurant with an empty menu.
        if (!await db.Restaurants.AnyAsync(r => r.Id == restaurantId, ct))
            throw new NotFoundException("Restaurant", restaurantId);

        var dishes = db.Dishes.Where(d => d.RestaurantId == restaurantId);

        if (query.Category is { } category)
            dishes = dishes.Where(d => d.Category == category);
        if (query.MaxPrice is { } maxPrice)
            dishes = dishes.Where(d => d.Price <= maxPrice);
        if (query.AvailableOnly)
            dishes = dishes.Where(d => d.IsAvailable);
        if (query.VegetarianOnly)
            dishes = dishes.Where(d => d.IsVegetarian);

        var sorted = (query.SortBy, query.SortDirection) switch
        {
            ("name", SortDirections.Asc) => dishes.OrderBy(d => d.Name),
            ("name", SortDirections.Desc) => dishes.OrderByDescending(d => d.Name),
            ("price", SortDirections.Asc) => dishes.OrderBy(d => d.Price),
            ("price", SortDirections.Desc) => dishes.OrderByDescending(d => d.Price),
            var other => throw new ArgumentOutOfRangeException(nameof(query), other, "The API should have refused this sort.")
        };

        return await sorted
            .ThenBy(d => d.Id)
            .Select(d => new DishResponse(d.Id, d.RestaurantId, d.Name, d.Description, d.Price, d.Category, d.IsVegetarian, d.IsAvailable))
            .ToPagedResultAsync(query, ct);
    }
}
