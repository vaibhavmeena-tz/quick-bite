using System.ComponentModel.DataAnnotations;
using QuickBite.Application.Common;
using QuickBite.Domain.Restaurants;

namespace QuickBite.Application.Restaurants;

// Requests hold only what the caller may choose. Id, IsOpen and JoinedAt are decided by us.
public sealed record CreateRestaurantRequest
{
    [Required, Text(Restaurant.MaxNameLength)]
    public string Name { get; init; } = "";

    [Required, Text(Restaurant.MaxCityLength)]
    public string City { get; init; } = "";
}

public sealed record RestaurantResponse(int Id, string Name, string City, bool IsOpen, DateTimeOffset JoinedAt)
{
    public static RestaurantResponse From(Restaurant r) => new(r.Id, r.Name, r.City, r.IsOpen, r.JoinedAt);
}

public sealed record RestaurantDetailsResponse(
    int Id, string Name, string City, bool IsOpen, DateTimeOffset JoinedAt, int AvailableDishes);

/// <summary>US-02. Everything is optional; the defaults give page 1 sorted by name.</summary>
public sealed record BrowseRestaurantsQuery : PageQuery
{
    [Text(Restaurant.MaxCityLength)]
    public string? City { get; init; }

    public bool OpenOnly { get; init; }

    [AllowedValues("name", "joinedAt", ErrorMessage = "SortBy must be 'name' or 'joinedAt'.")]
    public string SortBy { get; init; } = "name";

    [AllowedValues(SortDirections.Asc, SortDirections.Desc, ErrorMessage = SortDirections.Error)]
    public string SortDirection { get; init; } = SortDirections.Asc;
}

public sealed record SetRestaurantAvailabilityRequest
{
    // Nullable on purpose: with a plain bool, a forgotten field would quietly mean "close".
    [Required]
    public bool? IsOpen { get; init; }
}
