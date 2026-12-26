using QuickBite.Domain.Customers;
using QuickBite.Domain.Dishes;
using QuickBite.Domain.Orders;
using QuickBite.Domain.Restaurants;

namespace QuickBite.UnitTests.Orders;

/// <summary>Builds valid objects, so each test only shows the detail it is about.</summary>
internal static class Make
{
    public static readonly DateTimeOffset Now = new(2026, 1, 15, 12, 0, 0, TimeSpan.Zero);
    public static readonly DeliveryFeePolicy Fee = new(Amount: 40m, FreeFrom: 500m);

    public static Customer Customer() => WithId(Domain.Customers.Customer.SignUp("Asha Rao", "asha@example.com", "9876543210", Now), 7);

    public static Restaurant Restaurant(bool open = true, int id = 1)
    {
        var restaurant = WithId(Domain.Restaurants.Restaurant.Onboard("Spice Route", "Pune", Now), id);
        if (open)
            restaurant.Open();
        return restaurant;
    }

    public static Dish Dish(int id, decimal price, string name = "Paneer Tikka", int restaurantId = 1) =>
        WithId(Domain.Dishes.Dish.Create(restaurantId, name, null, price, DishCategory.Starter, isVegetarian: true), id);

    /// <summary>An order for one dish at this price.</summary>
    public static Order Order(decimal price = 320m) =>
        Domain.Orders.Order.Place(Customer(), Restaurant(), [new OrderItem(10, 1)], [Dish(10, price)], Fee, Now);

    /// <summary>The database normally hands out IDs. Only a test may set one, and only this way.</summary>
    private static T WithId<T>(T entity, int id) where T : class
    {
        typeof(T).GetProperty("Id")!.SetValue(entity, id);
        return entity;
    }
}
