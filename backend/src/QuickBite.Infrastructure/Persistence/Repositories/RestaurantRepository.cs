using Microsoft.EntityFrameworkCore;
using QuickBite.Domain.Restaurants;

namespace QuickBite.Infrastructure.Persistence.Repositories;

internal sealed class RestaurantRepository(QuickBiteDbContext db) : IRestaurantRepository
{
    public Task<Restaurant?> FindAsync(int id, CancellationToken ct) =>
        db.Restaurants.FirstOrDefaultAsync(r => r.Id == id, ct);

    public void Add(Restaurant restaurant) => db.Restaurants.Add(restaurant);
}
