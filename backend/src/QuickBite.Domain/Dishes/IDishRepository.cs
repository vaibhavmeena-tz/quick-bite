namespace QuickBite.Domain.Dishes;

public interface IDishRepository
{
    /// <summary>Finds a dish on this restaurant's menu. Another restaurant's dish counts as not found.</summary>
    Task<Dish?> FindAsync(int restaurantId, int dishId, CancellationToken ct);
    void Add(Dish dish);
}
