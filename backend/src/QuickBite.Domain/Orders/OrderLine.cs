using QuickBite.Domain.Dishes;

namespace QuickBite.Domain.Orders;

/// <summary>
/// One dish on an order, like one line on a printed bill. The name and price are copies made
/// when the order was placed, so later menu changes cannot rewrite the bill.
/// </summary>
public sealed class OrderLine
{
    private OrderLine() { } // EF Core

    internal OrderLine(Dish dish, int quantity)
    {
        DishId = dish.Id;
        DishName = dish.Name;
        UnitPrice = dish.Price;
        Quantity = quantity;
        LineTotal = dish.Price * quantity;
    }

    public int Id { get; private set; }
    public int DishId { get; private set; }
    public string DishName { get; private set; } = "";
    public decimal UnitPrice { get; private set; }
    public int Quantity { get; private set; }
    public decimal LineTotal { get; private set; }
}
