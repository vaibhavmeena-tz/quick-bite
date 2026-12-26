using System.Net;
using System.Net.Http.Json;
using QuickBite.Application.Dishes;
using QuickBite.Application.Restaurants;
using QuickBite.Domain.Dishes;

namespace QuickBite.IntegrationTests;

/// <summary>Sets up data through the API itself, so the setup cannot create anything a real caller could not.</summary>
internal static class TestData
{
    public static async Task<int> CreateRestaurantAsync(this HttpClient client, bool open = true)
    {
        var restaurant = await (await client.PostAsJsonAsync("/api/restaurants", new { name = "Spice Route", city = "Pune" }))
            .ReadAsync<RestaurantResponse>(HttpStatusCode.Created);

        if (open)
            await (await client.PatchAsJsonAsync($"/api/restaurants/{restaurant.Id}/availability", new { isOpen = true }))
                .ShouldBeAsync(HttpStatusCode.NoContent);

        return restaurant.Id;
    }

    public static async Task<int> CreateDishAsync(
        this HttpClient client, int restaurantId, decimal price, string name = "Paneer Tikka",
        DishCategory category = DishCategory.Starter, bool available = true)
    {
        var dish = await (await client.PostAsJsonAsync(
                $"/api/restaurants/{restaurantId}/dishes", new { name, price, category = category.ToString() }))
            .ReadAsync<DishResponse>(HttpStatusCode.Created);

        if (!available)
            await (await client.PatchAsJsonAsync(
                    $"/api/restaurants/{restaurantId}/dishes/{dish.Id}/availability", new { isAvailable = false }))
                .ShouldBeAsync(HttpStatusCode.NoContent);

        return dish.Id;
    }
}
