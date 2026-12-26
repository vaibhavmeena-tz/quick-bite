using Microsoft.EntityFrameworkCore;
using QuickBite.Domain.Dishes;

namespace QuickBite.Infrastructure.Persistence.Repositories;

internal sealed class DishRepository(QuickBiteDbContext db) : IDishRepository
{
    public Task<Dish?> FindAsync(int restaurantId, int dishId, CancellationToken ct) =>
        db.Dishes.FirstOrDefaultAsync(d => d.Id == dishId && d.RestaurantId == restaurantId, ct);

    public async Task<IReadOnlyList<Dish>> FindManyAsync(IReadOnlyCollection<int> dishIds, CancellationToken ct) =>
        await db.Dishes.Where(d => dishIds.Contains(d.Id)).ToListAsync(ct);

    public void Add(Dish dish) => db.Dishes.Add(dish);
}
