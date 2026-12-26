using QuickBite.Domain.Common;
using QuickBite.Domain.Customers;
using QuickBite.Domain.Dishes;
using QuickBite.Domain.Restaurants;

namespace QuickBite.Domain.Orders;

/// <summary>What the customer asked for: which dish, and how many.</summary>
public sealed record OrderItem(int DishId, int Quantity);

/// <summary>
/// A financial record. Nothing outside this class can change it, no method changes the money,
/// and an order that breaks a rule never comes into existence.
/// </summary>
public sealed class Order
{
    public const int MaxDishes = 20;
    public const int MaxQuantity = 10;
    public const int MaxCancellationReasonLength = 250;

    private readonly List<OrderLine> _lines = [];

    private Order() { } // EF Core

    public int Id { get; private set; }
    public int CustomerId { get; private set; }
    public int RestaurantId { get; private set; }
    public OrderStatus Status { get; private set; }
    public DateTimeOffset PlacedAt { get; private set; }
    public DateTimeOffset StatusChangedAt { get; private set; }

    /// <summary>Null when the order is not cancelled, or was cancelled before we asked for a reason (US-16).</summary>
    public string? CancellationReason { get; private set; }
    public DateTimeOffset? CancelledAt { get; private set; }

    public decimal Subtotal { get; private set; }
    public decimal DeliveryFee { get; private set; }
    public decimal Total { get; private set; }
    public IReadOnlyList<OrderLine> Lines => _lines;

    /// <summary>US-10. The only way to create an order.</summary>
    /// <param name="dishes">The dishes found for the requested IDs, whichever restaurant they belong to.</param>
    /// <exception cref="BusinessRuleException">The restaurant is closed, or some dishes cannot be ordered.</exception>
    public static Order Place(
        Customer customer, Restaurant restaurant, IReadOnlyCollection<OrderItem> items,
        IReadOnlyCollection<Dish> dishes, DeliveryFeePolicy deliveryFee, DateTimeOffset now)
    {
        GuardItems(items);

        if (!restaurant.IsOpen)
            throw new BusinessRuleException($"{restaurant.Name} is closed and is not taking orders.");

        var dishesById = dishes.ToDictionary(d => d.Id);

        // Collect every problem first, so the customer can fix the whole order in one go.
        var problems = items
            .Select(item => FindProblem(item.DishId, dishesById.GetValueOrDefault(item.DishId), restaurant))
            .OfType<string>()
            .ToList();
        if (problems.Count > 0)
            throw new BusinessRuleException("Some dishes cannot be ordered.", problems);

        var order = new Order
        {
            CustomerId = customer.Id,
            RestaurantId = restaurant.Id,
            Status = OrderStatus.Placed,
            PlacedAt = now,
            StatusChangedAt = now
        };
        order._lines.AddRange(items.Select(item => new OrderLine(dishesById[item.DishId], item.Quantity)));

        order.Subtotal = order._lines.Sum(line => line.LineTotal);
        order.DeliveryFee = deliveryFee.FeeFor(order.Subtotal);
        order.Total = order.Subtotal + order.DeliveryFee;
        return order;
    }

    /// <summary>US-13: one step forward at a time. Never skips, never goes back.</summary>
    public void MoveTo(OrderStatus next, DateTimeOffset now)
    {
        OrderStatus? allowed = Status switch
        {
            OrderStatus.Placed => OrderStatus.Preparing,
            OrderStatus.Preparing => OrderStatus.OutForDelivery,
            OrderStatus.OutForDelivery => OrderStatus.Delivered,
            _ => null
        };

        if (allowed is null)
            throw new ConflictException($"Order {Id} is {Status}, which is final.");
        if (next != allowed)
            throw new ConflictException($"Order {Id} is {Status}, so it can only move to {allowed}, not to {next}.");

        ChangeStatus(next, now);
    }

    /// <summary>US-14 and US-16: only while nobody has started cooking, and always with a reason.</summary>
    public void Cancel(string reason, DateTimeOffset now)
    {
        if (Status != OrderStatus.Placed)
            throw new ConflictException($"Order {Id} is {Status}. Only a Placed order can be cancelled.");

        CancellationReason = Guard.Text(reason, MaxCancellationReasonLength, nameof(reason));
        CancelledAt = now;
        ChangeStatus(OrderStatus.Cancelled, now);
    }

    private void ChangeStatus(OrderStatus next, DateTimeOffset now)
    {
        Status = next;
        StatusChangedAt = now;
    }

    private static string? FindProblem(int dishId, Dish? dish, Restaurant restaurant)
    {
        if (dish is null)
            return $"Dish {dishId} does not exist.";
        if (dish.RestaurantId != restaurant.Id)
            return $"{dish.Name} (dish {dishId}) is not on the menu of {restaurant.Name}.";
        if (!dish.IsAvailable)
            return $"{dish.Name} (dish {dishId}) is not available right now.";
        return null;
    }

    /// <summary>The API answers 400 for these before we get here, so failing here is a bug.</summary>
    private static void GuardItems(IReadOnlyCollection<OrderItem> items)
    {
        if (items.Count is 0 or > MaxDishes)
            throw new ArgumentException($"An order has 1 to {MaxDishes} dishes.", nameof(items));
        if (items.Any(item => item.Quantity is < 1 or > MaxQuantity))
            throw new ArgumentException($"Each quantity is 1 to {MaxQuantity}.", nameof(items));
        if (items.DistinctBy(item => item.DishId).Count() != items.Count)
            throw new ArgumentException("Each dish may appear only once.", nameof(items));
    }
}
