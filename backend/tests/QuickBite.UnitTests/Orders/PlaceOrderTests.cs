using System.Globalization;
using QuickBite.Domain.Common;
using QuickBite.Domain.Orders;

namespace QuickBite.UnitTests.Orders;

public class PlaceOrderTests
{
    [Theory] // the three examples from the assignment, plus one paisa over
    [InlineData("320.00", "40", "360.00")]
    [InlineData("499.99", "40", "539.99")]
    [InlineData("500.00", "0", "500.00")]
    [InlineData("500.01", "0", "500.01")]
    public void Place_ChargesDeliveryOnlyBelow500(string subtotal, string fee, string total)
    {
        var order = Make.Order(Money(subtotal));

        Assert.Equal((Money(subtotal), Money(fee), Money(total)), (order.Subtotal, order.DeliveryFee, order.Total));
    }

    [Fact]
    public void Place_AddsUpEveryLine()
    {
        var order = Order.Place(Make.Customer(), Make.Restaurant(),
            [new OrderItem(10, 3), new OrderItem(11, 2)],
            [Make.Dish(11, 60m, "Lassi"), Make.Dish(10, 33.33m)], Make.Fee, Make.Now);

        Assert.Equal([99.99m, 120m], order.Lines.Select(l => l.LineTotal)); // in the order they were asked for
        Assert.Equal(219.99m, order.Subtotal);
        Assert.Equal((OrderStatus.Placed, Make.Now), (order.Status, order.PlacedAt));
    }

    [Fact]
    public void Place_LaterMenuChange_DoesNotTouchTheOrder()
    {
        var dish = Make.Dish(10, 320m);
        var order = Order.Place(Make.Customer(), Make.Restaurant(), [new OrderItem(10, 1)], [dish], Make.Fee, Make.Now);

        dish.Edit("Renamed", null, 999m, dish.Category, dish.IsVegetarian);

        var line = Assert.Single(order.Lines);
        Assert.Equal(("Paneer Tikka", 320m, 360m), (line.DishName, line.UnitPrice, order.Total));
    }

    [Fact]
    public void Place_ClosedRestaurant_IsRefused()
    {
        var error = Assert.Throws<BusinessRuleException>(() => Order.Place(Make.Customer(), Make.Restaurant(open: false),
            [new OrderItem(10, 1)], [Make.Dish(10, 100m)], Make.Fee, Make.Now));

        Assert.Equal("Spice Route is closed and is not taking orders.", error.Message);
    }

    [Fact]
    public void Place_SeveralBadDishes_ReportsAllOfThemAtOnce()
    {
        var unavailable = Make.Dish(11, 100m, "Lassi");
        unavailable.MakeUnavailable();

        var error = Assert.Throws<BusinessRuleException>(() => Order.Place(Make.Customer(), Make.Restaurant(),
            [new OrderItem(10, 1), new OrderItem(11, 1), new OrderItem(12, 1), new OrderItem(13, 1)],
            [Make.Dish(10, 100m), unavailable, Make.Dish(12, 100m, "Pizza", restaurantId: 2)], Make.Fee, Make.Now));

        Assert.Equal(
        [
            "Lassi (dish 11) is not available right now.",
            "Pizza (dish 12) is not on the menu of Spice Route.",
            "Dish 13 does not exist."
        ], error.Problems);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(11)]
    public void Place_QuantityOutsideOneToTen_IsRefused(int quantity)
    {
        Assert.Throws<ArgumentException>(() => Order.Place(Make.Customer(), Make.Restaurant(),
            [new OrderItem(10, quantity)], [Make.Dish(10, 100m)], Make.Fee, Make.Now));
    }

    [Fact]
    public void Place_NoDishesTooManyOrTheSameTwice_IsRefused()
    {
        OrderItem[][] badLists = [[], [.. Enumerable.Range(1, 21).Select(id => new OrderItem(id, 1))], [new(10, 1), new(10, 2)]];

        Assert.All(badLists, items => Assert.Throws<ArgumentException>(() =>
            Order.Place(Make.Customer(), Make.Restaurant(), items, [Make.Dish(10, 100m)], Make.Fee, Make.Now)));
    }

    private static decimal Money(string value) => decimal.Parse(value, CultureInfo.InvariantCulture);
}
