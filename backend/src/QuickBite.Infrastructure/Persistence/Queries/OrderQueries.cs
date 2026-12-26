using Microsoft.EntityFrameworkCore;
using QuickBite.Application.Common;
using QuickBite.Application.Orders;
using QuickBite.Domain.Common;
using QuickBite.Domain.Orders;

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
                order.Subtotal, order.DeliveryFee, order.Total, order.CancellationReason, order.CancelledAt))
            .FirstOrDefaultAsync(ct)
        ?? throw new NotFoundException("Order", id);

    public async Task<PagedResult<OrderSummaryResponse>> BrowseByCustomerAsync(
        int customerId, BrowseOrdersQuery query, CancellationToken ct)
    {
        // A customer with no orders gets an empty list. A customer who does not exist gets a 404.
        if (!await db.Customers.AnyAsync(c => c.Id == customerId, ct))
            throw new NotFoundException("Customer", customerId);

        return await NewestFirst(db.Orders.Where(o => o.CustomerId == customerId), query).ToPagedResultAsync(query, ct);
    }

    public async Task<PagedResult<OrderSummaryResponse>> BrowseByRestaurantAsync(
        int restaurantId, BrowseOrdersQuery query, CancellationToken ct)
    {
        if (!await db.Restaurants.AnyAsync(r => r.Id == restaurantId, ct))
            throw new NotFoundException("Restaurant", restaurantId);

        return await NewestFirst(db.Orders.Where(o => o.RestaurantId == restaurantId), query).ToPagedResultAsync(query, ct);
    }

    private IQueryable<OrderSummaryResponse> NewestFirst(IQueryable<Order> orders, BrowseOrdersQuery query)
    {
        if (query.Status is { } status)
            orders = orders.Where(o => o.Status == status);

        return
            from order in orders
            join restaurant in db.Restaurants on order.RestaurantId equals restaurant.Id
            orderby order.PlacedAt descending, order.Id descending
            select new OrderSummaryResponse(
                order.Id, restaurant.Id, restaurant.Name, order.Status, order.PlacedAt, order.Lines.Count, order.Total);
    }
}
