using Microsoft.EntityFrameworkCore;
using QuickBite.Application.Common;
using QuickBite.Application.Restaurants;
using QuickBite.Domain.Common;

namespace QuickBite.Infrastructure.Persistence.Queries;

internal sealed class RestaurantQueries(QuickBiteDbContext db) : IRestaurantQueries
{
    public Task<PagedResult<RestaurantResponse>> BrowseAsync(BrowseRestaurantsQuery query, CancellationToken ct)
    {
        var restaurants = db.Restaurants.AsQueryable();

        // Each filter only adds to the SQL. Nothing runs until ToPagedResultAsync.
        if (!string.IsNullOrWhiteSpace(query.City))
        {
            var city = query.City.Trim().ToLower();
            restaurants = restaurants.Where(r => r.City.ToLower() == city);
        }

        if (query.OpenOnly)
            restaurants = restaurants.Where(r => r.IsOpen);

        var sorted = (query.SortBy, query.SortDirection) switch
        {
            ("name", SortDirections.Asc) => restaurants.OrderBy(r => r.Name),
            ("name", SortDirections.Desc) => restaurants.OrderByDescending(r => r.Name),
            ("joinedAt", SortDirections.Asc) => restaurants.OrderBy(r => r.JoinedAt),
            ("joinedAt", SortDirections.Desc) => restaurants.OrderByDescending(r => r.JoinedAt),
            var other => throw new ArgumentOutOfRangeException(nameof(query), other, "The API should have refused this sort.")
        };

        return sorted
            .ThenBy(r => r.Id)
            .Select(r => new RestaurantResponse(r.Id, r.Name, r.City, r.IsOpen, r.JoinedAt))
            .ToPagedResultAsync(query, ct);
    }

    public async Task<RestaurantDetailsResponse> GetAsync(int id, CancellationToken ct) =>
        await db.Restaurants
            .Where(r => r.Id == id)
            .Select(r => new RestaurantDetailsResponse(
                r.Id, r.Name, r.City, r.IsOpen, r.JoinedAt,
                db.Dishes.Count(d => d.RestaurantId == r.Id && d.IsAvailable)))
            .FirstOrDefaultAsync(ct)
        ?? throw new NotFoundException("Restaurant", id);
}
