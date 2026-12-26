using Microsoft.EntityFrameworkCore;
using Npgsql;
using QuickBite.Application.Common;
using QuickBite.Application.Customers;
using QuickBite.Domain.Common;
using QuickBite.Domain.Customers;
using QuickBite.Domain.Dishes;
using QuickBite.Domain.Orders;
using QuickBite.Domain.Restaurants;
using QuickBite.Infrastructure.Persistence.Configurations;

namespace QuickBite.Infrastructure.Persistence;

/// <summary>One short session with the database, created for each request.</summary>
public sealed class QuickBiteDbContext(DbContextOptions<QuickBiteDbContext> options) : DbContext(options), IUnitOfWork
{
    public DbSet<Restaurant> Restaurants => Set<Restaurant>();
    public DbSet<Dish> Dishes => Set<Dish>();
    public DbSet<Customer> Customers => Set<Customer>();
    public DbSet<Order> Orders => Set<Order>();

    protected override void OnModelCreating(ModelBuilder modelBuilder) =>
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(QuickBiteDbContext).Assembly);

    /// <summary>
    /// Some rules can only be settled by the database, when two requests arrive together.
    /// Its refusals are translated here, so nobody outside this project meets a PostgreSQL error.
    /// </summary>
    async Task IUnitOfWork.SaveChangesAsync(CancellationToken ct)
    {
        try
        {
            await SaveChangesAsync(ct);
        }
        catch (DbUpdateException e) when (e.InnerException is PostgresException
        {
            SqlState: PostgresErrorCodes.UniqueViolation,
            ConstraintName: CustomerConfiguration.UniqueEmailIndex
        })
        {
            throw new ConflictException(CustomerErrors.EmailTaken);
        }
        catch (DbUpdateConcurrencyException)
        {
            throw new ConflictException("Someone else changed this at the same moment. Load it again and retry.");
        }
    }
}
