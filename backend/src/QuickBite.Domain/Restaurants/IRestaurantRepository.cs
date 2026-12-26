namespace QuickBite.Domain.Restaurants;

public interface IRestaurantRepository
{
    Task<Restaurant?> FindAsync(int id, CancellationToken ct);
    void Add(Restaurant restaurant);
}
