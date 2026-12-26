using Microsoft.EntityFrameworkCore;
using QuickBite.Application.Common;
using QuickBite.Domain.Dishes;
using QuickBite.Domain.Restaurants;

namespace QuickBite.Infrastructure.Persistence;

/// <summary>One short session with the database, created for each request.</summary>
public sealed class QuickBiteDbContext(DbContextOptions<QuickBiteDbContext> options) : DbContext(options), IUnitOfWork
{
    public DbSet<Restaurant> Restaurants => Set<Restaurant>();
    public DbSet<Dish> Dishes => Set<Dish>();

    protected override void OnModelCreating(ModelBuilder modelBuilder) =>
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(QuickBiteDbContext).Assembly);

    async Task IUnitOfWork.SaveChangesAsync(CancellationToken ct) => await SaveChangesAsync(ct);
}
