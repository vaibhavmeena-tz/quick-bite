using Microsoft.EntityFrameworkCore;
using QuickBite.Application.Restaurants;
using QuickBite.Domain.Common;

namespace QuickBite.Infrastructure.Persistence.Queries;

internal sealed class RestaurantQueries(QuickBiteDbContext db) : IRestaurantQueries
{
    public async Task<RestaurantDetailsResponse> GetAsync(int id, CancellationToken ct) =>
        await db.Restaurants
            .Where(r => r.Id == id)
            .Select(r => new RestaurantDetailsResponse(r.Id, r.Name, r.City, r.IsOpen, r.JoinedAt, 0))
            .FirstOrDefaultAsync(ct)
        ?? throw new NotFoundException("Restaurant", id);
}
