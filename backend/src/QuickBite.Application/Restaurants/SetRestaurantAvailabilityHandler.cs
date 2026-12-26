using QuickBite.Application.Common;
using QuickBite.Domain.Common;
using QuickBite.Domain.Restaurants;

namespace QuickBite.Application.Restaurants;

/// <summary>US-04. Opening an open restaurant is not an error: the caller gets the state they asked for.</summary>
public sealed class SetRestaurantAvailabilityHandler(IRestaurantRepository restaurants, IUnitOfWork unitOfWork)
{
    public async Task HandleAsync(int id, SetRestaurantAvailabilityRequest request, CancellationToken ct)
    {
        var restaurant = await restaurants.FindAsync(id, ct) ?? throw new NotFoundException("Restaurant", id);

        if (request.IsOpen!.Value)
            restaurant.Open();
        else
            restaurant.Close();

        await unitOfWork.SaveChangesAsync(ct);
    }
}
