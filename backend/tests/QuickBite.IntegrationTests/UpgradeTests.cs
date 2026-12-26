using Microsoft.EntityFrameworkCore;
using Npgsql;
using QuickBite.Domain.Orders;
using QuickBite.Infrastructure.Persistence;

namespace QuickBite.IntegrationTests;

/// <summary>
/// Sprint 2 must upgrade a database that is already in use, not recreate it. This builds the
/// Sprint 1 database, fills it the way Sprint 1 did, upgrades it, and looks for losses.
/// </summary>
[Collection(ApiCollection.Name)]
public class UpgradeTests(QuickBiteApi api)
{
    private const string LastSprint1Migration = "AddOrders";

    [Fact]
    public async Task Upgrade_FromSprint1_KeepsEveryRow()
    {
        var connectionString = new NpgsqlConnectionStringBuilder(api.ConnectionString) { Database = $"upgrade_{Guid.NewGuid():N}" };
        await using var db = new QuickBiteDbContext(
            new DbContextOptionsBuilder<QuickBiteDbContext>().UseNpgsql(connectionString.ConnectionString).Options);

        await db.Database.MigrateAsync(LastSprint1Migration);
        await db.Database.ExecuteSqlRawAsync("""
            INSERT INTO "Restaurants" ("Id", "Name", "City", "IsOpen", "JoinedAt") VALUES (1, 'Spice Route', 'Pune', true, now());
            INSERT INTO "Customers" ("Id", "FullName", "Email", "Phone", "JoinedAt") VALUES (1, 'Asha Rao', 'asha@example.com', '9876543210', now());
            INSERT INTO "Dishes" ("Id", "RestaurantId", "Name", "Price", "Category", "IsAvailable") VALUES (1, 1, 'Dal', 240, 'MainCourse', true);
            INSERT INTO "Orders" ("Id", "CustomerId", "RestaurantId", "Status", "PlacedAt", "StatusChangedAt", "Subtotal", "DeliveryFee", "Total")
                VALUES (1, 1, 1, 'Cancelled', now(), now(), 240, 40, 280);
            INSERT INTO "OrderLines" ("OrderId", "DishId", "DishName", "UnitPrice", "Quantity", "LineTotal") VALUES (1, 1, 'Dal', 240, 1, 240);
            """);

        await db.Database.MigrateAsync();

        var dish = await db.Dishes.SingleAsync();
        Assert.Equal(("Dal", 240m, false), (dish.Name, dish.Price, dish.IsVegetarian));

        var order = await db.Orders.Include(o => o.Lines).SingleAsync();
        Assert.Equal((OrderStatus.Cancelled, 280m, "Dal"), (order.Status, order.Total, order.Lines[0].DishName));
        Assert.Null(order.CancellationReason); // still a valid order, only without a reason
        Assert.Null(order.CancelledAt);
    }
}
