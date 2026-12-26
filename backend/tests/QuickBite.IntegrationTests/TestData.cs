using System.Net;
using System.Net.Http.Json;
using QuickBite.Application.Customers;
using QuickBite.Application.Dishes;
using QuickBite.Application.Orders;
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

    public static async Task<int> CreateCustomerAsync(this HttpClient client) =>
        (await (await client.PostAsJsonAsync("/api/customers",
                new { fullName = "Asha Rao", email = $"asha-{Guid.NewGuid():N}@example.com", phone = "9876543210" }))
            .ReadAsync<CustomerResponse>(HttpStatusCode.Created)).Id;

    public static Task<HttpResponseMessage> PostOrderAsync(
        this HttpClient client, int customerId, int restaurantId, params (int DishId, int Quantity)[] items) =>
        client.PostAsJsonAsync("/api/orders",
            new { customerId, restaurantId, items = items.Select(i => new { dishId = i.DishId, quantity = i.Quantity }) });

    /// <summary>A new customer, restaurant and dish, and one order that was just placed.</summary>
    public static async Task<OrderResponse> CreateOrderAsync(this HttpClient client)
    {
        var restaurantId = await client.CreateRestaurantAsync();
        var dishId = await client.CreateDishAsync(restaurantId, 320m);
        return await (await client.PostOrderAsync(await client.CreateCustomerAsync(), restaurantId, (dishId, 1)))
            .ReadAsync<OrderResponse>(HttpStatusCode.Created);
    }
}
