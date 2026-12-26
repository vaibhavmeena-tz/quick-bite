using QuickBite.Application.Common;
using QuickBite.Domain.Common;
using QuickBite.Domain.Dishes;

namespace QuickBite.Application.Dishes;

/// <summary>US-07.</summary>
public sealed class SetDishAvailabilityHandler(IDishRepository dishes, IUnitOfWork unitOfWork)
{
    public async Task HandleAsync(int restaurantId, int dishId, SetDishAvailabilityRequest request, CancellationToken ct)
    {
        var dish = await dishes.FindAsync(restaurantId, dishId, ct) ?? throw new NotFoundException("Dish", dishId);

        if (request.IsAvailable!.Value)
            dish.MakeAvailable();
        else
            dish.MakeUnavailable();

        await unitOfWork.SaveChangesAsync(ct);
    }
}
