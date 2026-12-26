using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using QuickBite.Application.Common;
using QuickBite.Application.Customers;
using QuickBite.Application.Dishes;
using QuickBite.Application.Orders;
using QuickBite.Application.Restaurants;
using QuickBite.Domain.Customers;
using QuickBite.Domain.Dishes;
using QuickBite.Domain.Orders;
using QuickBite.Domain.Restaurants;
using QuickBite.Infrastructure.Persistence;
using QuickBite.Infrastructure.Persistence.Queries;
using QuickBite.Infrastructure.Persistence.Repositories;

namespace QuickBite.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(this IServiceCollection services, string connectionString)
    {
        services.AddDbContext<QuickBiteDbContext>(options => options.UseNpgsql(connectionString));

        // The same DbContext, seen as "the thing that saves". Scoped: one per request.
        services.AddScoped<IUnitOfWork>(sp => sp.GetRequiredService<QuickBiteDbContext>());

        services.AddScoped<IRestaurantRepository, RestaurantRepository>();
        services.AddScoped<IDishRepository, DishRepository>();
        services.AddScoped<ICustomerRepository, CustomerRepository>();
        services.AddScoped<IOrderRepository, OrderRepository>();
        services.AddScoped<IRestaurantQueries, RestaurantQueries>();
        services.AddScoped<IDishQueries, DishQueries>();
        services.AddScoped<ICustomerQueries, CustomerQueries>();
        services.AddScoped<IOrderQueries, OrderQueries>();

        return services;
    }
}
