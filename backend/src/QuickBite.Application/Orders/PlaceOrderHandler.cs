using Microsoft.Extensions.Logging;
using QuickBite.Application.Common;
using QuickBite.Domain.Common;
using QuickBite.Domain.Customers;
using QuickBite.Domain.Dishes;
using QuickBite.Domain.Orders;
using QuickBite.Domain.Restaurants;

namespace QuickBite.Application.Orders;

/// <summary>
/// US-10. Fetches what the rules need, lets Order.Place decide, then saves everything in one
/// transaction. When a rule says no, an exception leaves this method before anything is saved.
/// </summary>
public sealed class PlaceOrderHandler(
    ICustomerRepository customers, IRestaurantRepository restaurants, IDishRepository dishes, IOrderRepository orders,
    IUnitOfWork unitOfWork, DeliveryFeePolicy deliveryFee, TimeProvider clock, ILogger<PlaceOrderHandler> logger)
{
    public async Task<int> HandleAsync(PlaceOrderRequest request, CancellationToken ct)
    {
        var customerId = request.CustomerId!.Value;
        var restaurantId = request.RestaurantId!.Value;
        var items = request.Items.Select(item => new OrderItem(item.DishId!.Value, item.Quantity!.Value)).ToList();

        var customer = await customers.FindAsync(customerId, ct) ?? throw new NotFoundException("Customer", customerId);
        var restaurant = await restaurants.FindAsync(restaurantId, ct) ?? throw new NotFoundException("Restaurant", restaurantId);
        var orderedDishes = await dishes.FindManyAsync(items.Select(item => item.DishId).ToList(), ct);

        var order = Order.Place(customer, restaurant, items, orderedDishes, deliveryFee, clock.GetUtcNow());

        orders.Add(order);
        await unitOfWork.SaveChangesAsync(ct);

        logger.LogInformation(
            "Order {OrderId} placed by customer {CustomerId} at restaurant {RestaurantId}, dishes: {DishCount}, total: {Total}",
            order.Id, customer.Id, restaurant.Id, order.Lines.Count, order.Total);

        return order.Id;
    }
}
