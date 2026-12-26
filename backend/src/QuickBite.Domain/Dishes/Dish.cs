using QuickBite.Domain.Common;

namespace QuickBite.Domain.Dishes;

/// <summary>
/// One dish on a restaurant's menu. It holds the restaurant's ID, not the restaurant itself:
/// changing one dish must not mean loading a whole menu.
/// </summary>
public sealed class Dish
{
    public const int MaxNameLength = 100;
    public const int MaxDescriptionLength = 500;
    public const decimal MaxPrice = 10_000m;

    private Dish() { } // EF Core

    public int Id { get; private set; }
    public int RestaurantId { get; private set; }
    public string Name { get; private set; } = "";
    public string? Description { get; private set; }
    public decimal Price { get; private set; }
    public DishCategory Category { get; private set; }
    public bool IsVegetarian { get; private set; }
    public bool IsAvailable { get; private set; }

    /// <summary>A new dish can be ordered straight away (US-05).</summary>
    public static Dish Create(int restaurantId, string name, string? description, decimal price, DishCategory category, bool isVegetarian)
    {
        var dish = new Dish { RestaurantId = restaurantId, IsAvailable = true };
        dish.Edit(name, description, price, category, isVegetarian);
        return dish;
    }

    /// <summary>Changes the menu only. Placed orders keep their own copy of the name and price (US-06).</summary>
    public void Edit(string name, string? description, decimal price, DishCategory category, bool isVegetarian)
    {
        Name = Guard.Text(name, MaxNameLength, nameof(name));
        Description = string.IsNullOrWhiteSpace(description)
            ? null
            : Guard.Text(description, MaxDescriptionLength, nameof(description));
        Price = IsValidPrice(price)
            ? price
            : throw new ArgumentOutOfRangeException(nameof(price), price, "Not a valid dish price.");
        Category = category;
        IsVegetarian = isVegetarian;
    }

    public void MakeAvailable() => IsAvailable = true;

    /// <summary>Dishes are never deleted, because old orders point at them (US-07).</summary>
    public void MakeUnavailable() => IsAvailable = false;

    /// <summary>More than 0, at most 10,000, and no part of a paisa.</summary>
    public static bool IsValidPrice(decimal price) =>
        price is > 0 and <= MaxPrice && decimal.Round(price, 2) == price;
}
