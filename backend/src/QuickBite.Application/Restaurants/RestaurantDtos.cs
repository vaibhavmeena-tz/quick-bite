using System.ComponentModel.DataAnnotations;
using QuickBite.Domain.Restaurants;

namespace QuickBite.Application.Restaurants;

// Requests hold only what the caller may choose. Id, IsOpen and JoinedAt are decided by us.
public sealed record CreateRestaurantRequest
{
    [Required, StringLength(Restaurant.MaxNameLength)]
    public string Name { get; init; } = "";

    [Required, StringLength(Restaurant.MaxCityLength)]
    public string City { get; init; } = "";
}

public sealed record RestaurantResponse(int Id, string Name, string City, bool IsOpen, DateTimeOffset JoinedAt)
{
    public static RestaurantResponse From(Restaurant r) => new(r.Id, r.Name, r.City, r.IsOpen, r.JoinedAt);
}

public sealed record RestaurantDetailsResponse(
    int Id, string Name, string City, bool IsOpen, DateTimeOffset JoinedAt, int AvailableDishes);
