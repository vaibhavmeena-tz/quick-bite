using Microsoft.Extensions.DependencyInjection;
using QuickBite.Application.Customers;
using QuickBite.Application.Dishes;
using QuickBite.Application.Orders;
using QuickBite.Application.Restaurants;

namespace QuickBite.Application;

public static class DependencyInjection
{
    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
        services.AddSingleton(TimeProvider.System);

        services.AddScoped<OnboardRestaurantHandler>();
        services.AddScoped<SetRestaurantAvailabilityHandler>();
        services.AddScoped<AddDishHandler>();
        services.AddScoped<EditDishHandler>();
        services.AddScoped<SetDishAvailabilityHandler>();
        services.AddScoped<SignUpCustomerHandler>();
        services.AddScoped<PlaceOrderHandler>();
        services.AddScoped<ChangeOrderStatusHandler>();
        services.AddScoped<CancelOrderHandler>();

        return services;
    }
}
