using QuickBite.Domain.Dishes;

namespace QuickBite.UnitTests.Dishes;

public class DishTests
{
    [Fact]
    public void Create_NewDish_IsAvailable()
    {
        var dish = Dish.Create(1, "Paneer Tikka", "  ", 220m, DishCategory.Starter, isVegetarian: true);

        Assert.True(dish.IsAvailable);
        Assert.Null(dish.Description); // blank text is the same as no text
    }

    [Theory]
    [InlineData("0.01", true)]
    [InlineData("10000", true)]
    [InlineData("0", false)]
    [InlineData("-5", false)]
    [InlineData("10000.01", false)]
    [InlineData("99.999", false)]
    [InlineData("99.990", true)] // a zero at the end is still two decimals
    public void IsValidPrice_ChecksTheEdges(string price, bool expected)
    {
        Assert.Equal(expected, Dish.IsValidPrice(decimal.Parse(price, System.Globalization.CultureInfo.InvariantCulture)));
    }

    [Fact]
    public void Edit_InvalidPrice_IsRefused()
    {
        var dish = Dish.Create(1, "Paneer Tikka", null, 220m, DishCategory.Starter, isVegetarian: true);

        Assert.Throws<ArgumentOutOfRangeException>(() => dish.Edit("Paneer Tikka", null, 0m, DishCategory.Starter, isVegetarian: true));
    }
}
