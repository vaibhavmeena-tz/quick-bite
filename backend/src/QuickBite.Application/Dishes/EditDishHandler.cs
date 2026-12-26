using QuickBite.Application.Common;
using QuickBite.Domain.Common;
using QuickBite.Domain.Dishes;

namespace QuickBite.Application.Dishes;

/// <summary>US-06.</summary>
public sealed class EditDishHandler(IDishRepository dishes, IUnitOfWork unitOfWork)
{
    public async Task<DishResponse> HandleAsync(int restaurantId, int dishId, SaveDishRequest request, CancellationToken ct)
    {
        var dish = await dishes.FindAsync(restaurantId, dishId, ct) ?? throw new NotFoundException("Dish", dishId);

        dish.Edit(request.Name, request.Description, request.Price!.Value, request.Category!.Value, request.IsVegetarian);
        await unitOfWork.SaveChangesAsync(ct);

        return DishResponse.From(dish);
    }
}
