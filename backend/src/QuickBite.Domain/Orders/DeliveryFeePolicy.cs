namespace QuickBite.Domain.Orders;

/// <summary>What delivery costs. The numbers come from configuration; the rule lives here.</summary>
public sealed record DeliveryFeePolicy(decimal Amount, decimal FreeFrom)
{
    public decimal FeeFor(decimal subtotal) => subtotal >= FreeFrom ? 0m : Amount;
}
