using Microsoft.EntityFrameworkCore;
using QuickBite.Application.Orders;
using QuickBite.Domain.Common;

namespace QuickBite.Infrastructure.Persistence.Queries;

internal sealed class OrderQueries(QuickBiteDbContext db) : IOrderQueries
{
    /// <summary>One SQL statement, whether the order has 1 dish or 20.</summary>
    public async Task<OrderResponse> GetAsync(int id, CancellationToken ct) =>
        await (
            from order in db.Orders
            join restaurant in db.Restaurants on order.RestaurantId equals restaurant.Id
            join customer in db.Customers on order.CustomerId equals customer.Id
            where order.Id == id
            select new OrderResponse(
                order.Id, order.Status, restaurant.Id, restaurant.Name, customer.Id, customer.FullName,
                order.PlacedAt, order.StatusChangedAt,
                order.Lines
                    .OrderBy(l => l.Id)
                    .Select(l => new OrderLineResponse(l.DishId, l.DishName, l.UnitPrice, l.Quantity, l.LineTotal))
                    .ToList(),
                order.Subtotal, order.DeliveryFee, order.Total))
            .FirstOrDefaultAsync(ct)
        ?? throw new NotFoundException("Order", id);
}
