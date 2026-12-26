using Microsoft.Extensions.DependencyInjection;
using QuickBite.Application.Restaurants;

namespace QuickBite.Application;

public static class DependencyInjection
{
    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
        services.AddSingleton(TimeProvider.System);

        services.AddScoped<OnboardRestaurantHandler>();
        services.AddScoped<SetRestaurantAvailabilityHandler>();

        return services;
    }
}
