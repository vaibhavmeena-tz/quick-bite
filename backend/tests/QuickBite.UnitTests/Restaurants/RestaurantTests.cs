using QuickBite.Domain.Restaurants;

namespace QuickBite.UnitTests.Restaurants;

public class RestaurantTests
{
    private static readonly DateTimeOffset Now = new(2026, 1, 15, 12, 0, 0, TimeSpan.Zero);

    [Fact]
    public void Onboard_NewRestaurant_StartsClosedAndRecordsWhenItJoined()
    {
        var restaurant = Restaurant.Onboard("  Spice Route ", "Pune", Now);

        Assert.False(restaurant.IsOpen);
        Assert.Equal(Now, restaurant.JoinedAt);
        Assert.Equal("Spice Route", restaurant.Name);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void Onboard_BlankName_IsRefused(string name)
    {
        Assert.Throws<ArgumentException>(() => Restaurant.Onboard(name, "Pune", Now));
    }

    [Fact]
    public void OpenThenClose_ChangesOnlyWhetherItIsOpen()
    {
        var restaurant = Restaurant.Onboard("Spice Route", "Pune", Now);

        restaurant.Open();
        Assert.True(restaurant.IsOpen);

        restaurant.Close();
        Assert.False(restaurant.IsOpen);
    }
}
