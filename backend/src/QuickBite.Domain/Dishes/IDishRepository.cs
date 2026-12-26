namespace QuickBite.Domain.Dishes;

public interface IDishRepository
{
    /// <summary>Finds a dish on this restaurant's menu. Another restaurant's dish counts as not found.</summary>
    Task<Dish?> FindAsync(int restaurantId, int dishId, CancellationToken ct);

    /// <summary>Finds many dishes in one query, from any restaurant. Unknown IDs are simply missing from the result.</summary>
    Task<IReadOnlyList<Dish>> FindManyAsync(IReadOnlyCollection<int> dishIds, CancellationToken ct);

    void Add(Dish dish);
}
