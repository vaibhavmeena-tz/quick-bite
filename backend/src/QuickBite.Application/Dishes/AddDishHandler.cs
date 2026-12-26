using QuickBite.Application.Common;
using QuickBite.Domain.Common;
using QuickBite.Domain.Dishes;
using QuickBite.Domain.Restaurants;

namespace QuickBite.Application.Dishes;

/// <summary>US-05.</summary>
public sealed class AddDishHandler(IRestaurantRepository restaurants, IDishRepository dishes, IUnitOfWork unitOfWork)
{
    public async Task<DishResponse> HandleAsync(int restaurantId, SaveDishRequest request, CancellationToken ct)
    {
        var restaurant = await restaurants.FindAsync(restaurantId, ct)
            ?? throw new NotFoundException("Restaurant", restaurantId);

        var dish = Dish.Create(
            restaurant.Id, request.Name, request.Description, request.Price!.Value, request.Category!.Value, request.IsVegetarian);

        dishes.Add(dish);
        await unitOfWork.SaveChangesAsync(ct);

        return DishResponse.From(dish);
    }
}
