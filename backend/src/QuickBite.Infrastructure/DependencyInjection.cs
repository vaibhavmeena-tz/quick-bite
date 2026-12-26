using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using QuickBite.Application.Common;
using QuickBite.Application.Restaurants;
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
        services.AddScoped<IRestaurantQueries, RestaurantQueries>();

        return services;
    }
}
