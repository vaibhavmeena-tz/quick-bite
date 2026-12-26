using System.ComponentModel.DataAnnotations;
using QuickBite.Application.Common;
using QuickBite.Domain.Dishes;

namespace QuickBite.Application.Dishes;

/// <summary>Adding and editing a dish take the same fields under the same rules (US-05, US-06).</summary>
public sealed record SaveDishRequest
{
    [Required, StringLength(Dish.MaxNameLength)]
    public string Name { get; init; } = "";

    [StringLength(Dish.MaxDescriptionLength)]
    public string? Description { get; init; }

    // Nullable so that a forgotten field is reported, instead of quietly becoming 0 or Starter.
    [Required, DishPrice]
    public decimal? Price { get; init; }

    [Required]
    public DishCategory? Category { get; init; }

    /// <summary>Left out means "not vegetarian" (US-15), the safe way to be wrong for someone who eats no meat.</summary>
    public bool IsVegetarian { get; init; }
}

/// <summary>Uses the domain's own rule, so the limit is written down once.</summary>
public sealed class DishPriceAttribute() : ValidationAttribute(
    "Price must be more than 0, at most 10,000, and have no more than 2 decimals.")
{
    public override bool IsValid(object? value) => value is null || (value is decimal price && Dish.IsValidPrice(price));
}

public sealed record SetDishAvailabilityRequest
{
    [Required]
    public bool? IsAvailable { get; init; }
}

public sealed record DishResponse(
    int Id, int RestaurantId, string Name, string? Description, decimal Price, DishCategory Category,
    bool IsVegetarian, bool IsAvailable)
{
    public static DishResponse From(Dish d) =>
        new(d.Id, d.RestaurantId, d.Name, d.Description, d.Price, d.Category, d.IsVegetarian, d.IsAvailable);
}

/// <summary>US-08.</summary>
public sealed record BrowseMenuQuery : PageQuery
{
    public DishCategory? Category { get; init; }

    [Range(0d, 1_000_000d)]
    public decimal? MaxPrice { get; init; }

    public bool AvailableOnly { get; init; }

    public bool VegetarianOnly { get; init; }

    [AllowedValues("name", "price", ErrorMessage = "SortBy must be 'name' or 'price'.")]
    public string SortBy { get; init; } = "name";

    [AllowedValues(SortDirections.Asc, SortDirections.Desc, ErrorMessage = SortDirections.Error)]
    public string SortDirection { get; init; } = SortDirections.Asc;
}
