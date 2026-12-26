using QuickBite.Application.Common;
using QuickBite.Domain.Restaurants;

namespace QuickBite.Application.Restaurants;

/// <summary>US-01. Create, save, reply. The rule "starts closed" lives in Restaurant, not here.</summary>
public sealed class OnboardRestaurantHandler(IRestaurantRepository restaurants, IUnitOfWork unitOfWork, TimeProvider clock)
{
    public async Task<RestaurantResponse> HandleAsync(CreateRestaurantRequest request, CancellationToken ct)
    {
        var restaurant = Restaurant.Onboard(request.Name, request.City, clock.GetUtcNow());

        restaurants.Add(restaurant);
        await unitOfWork.SaveChangesAsync(ct);

        return RestaurantResponse.From(restaurant);
    }
}
