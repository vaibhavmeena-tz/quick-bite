using System.ComponentModel.DataAnnotations;
using QuickBite.Application.Common;
using QuickBite.Domain.Orders;

namespace QuickBite.Application.Orders;

/// <summary>US-10. There is no price here: the customer says what they want, we say what it costs.</summary>
public sealed record PlaceOrderRequest
{
    [Required]
    public int? CustomerId { get; init; }

    [Required]
    public int? RestaurantId { get; init; }

    [Required, OrderItems]
    public IReadOnlyList<OrderItemRequest> Items { get; init; } = [];
}

public sealed record OrderItemRequest
{
    [Required]
    public int? DishId { get; init; }

    [Required, Range(1, Order.MaxQuantity)]
    public int? Quantity { get; init; }
}

/// <summary>Rules about the list as a whole. Each item checks its own fields.</summary>
public sealed class OrderItemsAttribute : ValidationAttribute
{
    protected override ValidationResult? IsValid(object? value, ValidationContext context)
    {
        if (value is not IReadOnlyList<OrderItemRequest?> items)
            return ValidationResult.Success; // [Required] reports a missing list

        if (items.Count is 0 or > Order.MaxDishes)
            return Error($"An order must have 1 to {Order.MaxDishes} different dishes.");
        if (items.Contains(null))
            return Error("An order item cannot be null.");

        var repeated = items
            .Where(item => item!.DishId is not null)
            .GroupBy(item => item!.DishId)
            .Where(group => group.Count() > 1)
            .Select(group => group.Key)
            .ToList();

        return repeated.Count == 0
            ? ValidationResult.Success
            : Error($"Each dish may appear only once. Repeated: {string.Join(", ", repeated)}. Use quantity instead.");

        ValidationResult Error(string message) => new(message, [context.MemberName!]);
    }
}

/// <summary>US-16.</summary>
public sealed record CancelOrderRequest
{
    [Required, StringLength(Order.MaxCancellationReasonLength)]
    public string Reason { get; init; } = "";
}

/// <summary>US-11.</summary>
public sealed record OrderResponse(
    int Id, OrderStatus Status, int RestaurantId, string RestaurantName, int CustomerId, string CustomerName,
    DateTimeOffset PlacedAt, DateTimeOffset StatusChangedAt, IReadOnlyList<OrderLineResponse> Lines,
    decimal Subtotal, decimal DeliveryFee, decimal Total, string? CancellationReason, DateTimeOffset? CancelledAt);

public sealed record OrderLineResponse(int DishId, string DishName, decimal UnitPrice, int Quantity, decimal LineTotal);

/// <summary>US-12. Always newest first.</summary>
public sealed record BrowseOrdersQuery : PageQuery
{
    public OrderStatus? Status { get; init; }
}

/// <summary>One row of a list. No dishes, only how many there are.</summary>
public sealed record OrderSummaryResponse(
    int Id, int RestaurantId, string RestaurantName, OrderStatus Status, DateTimeOffset PlacedAt, int DishCount, decimal Total);

/// <summary>US-13.</summary>
public sealed record ChangeOrderStatusRequest
{
    [Required]
    // No braces in an ErrorMessage: it is a format string, so "{id}" would throw.
    [DeniedValues(OrderStatus.Cancelled, ErrorMessage = "To cancel an order, POST to its /cancel address instead.")]
    public OrderStatus? Status { get; init; }
}
