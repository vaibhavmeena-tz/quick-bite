using System.Net;
using System.Net.Http.Json;
using QuickBite.Application.Common;
using QuickBite.Application.Dishes;
using QuickBite.Application.Restaurants;
using QuickBite.Domain.Dishes;

namespace QuickBite.IntegrationTests;

[Collection(ApiCollection.Name)]
public class DishTests(QuickBiteApi api)
{
    private readonly HttpClient _client = api.CreateClient();

    [Fact]
    public async Task Add_ValidDish_Returns201AndIsAvailable()
    {
        var restaurantId = await _client.CreateRestaurantAsync();

        var response = await _client.PostAsJsonAsync($"/api/restaurants/{restaurantId}/dishes",
            new { name = "Dal Makhani", description = "Slow cooked", price = 249.50m, category = "MainCourse" });

        var dish = await response.ReadAsync<DishResponse>(HttpStatusCode.Created);
        Assert.Equal((249.50m, DishCategory.MainCourse, true), (dish.Price, dish.Category, dish.IsAvailable));
    }

    [Theory]
    [InlineData("""{ "price": 100, "category": "Starter" }""", "Name")]
    [InlineData("""{ "name": "Soup", "category": "Starter" }""", "Price")]
    [InlineData("""{ "name": "Soup", "price": 100 }""", "Category")]
    [InlineData("""{ "name": "Soup", "price": 0, "category": "Starter" }""", "Price")]
    [InlineData("""{ "name": "Soup", "price": 10000.01, "category": "Starter" }""", "Price")]
    [InlineData("""{ "name": "Soup", "price": 99.999, "category": "Starter" }""", "Price")]
    [InlineData("""{ "name": "Soup", "price": 100, "category": "Snack" }""", "category")]
    [InlineData("""{ "name": "Soup", "price": 100, "category": 1 }""", "category")]
    public async Task Add_InvalidDish_Returns400NamingTheField(string json, string field)
    {
        var restaurantId = await _client.CreateRestaurantAsync();

        var response = await _client.PostAsync($"/api/restaurants/{restaurantId}/dishes",
            new StringContent(json, System.Text.Encoding.UTF8, "application/json"));

        var problem = await response.ProblemAsync(HttpStatusCode.BadRequest);
        Assert.True(problem.HasErrorFor(field), problem.ToString());
    }

    [Fact]
    public async Task Add_UnknownRestaurant_Returns404()
    {
        var response = await _client.PostAsJsonAsync("/api/restaurants/999999/dishes",
            new { name = "Soup", price = 100, category = "Starter" });

        await response.ProblemAsync(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task Edit_Dish_ChangesTheMenu()
    {
        var restaurantId = await _client.CreateRestaurantAsync();
        var dishId = await _client.CreateDishAsync(restaurantId, 220m);

        var edited = await (await _client.PutAsJsonAsync($"/api/restaurants/{restaurantId}/dishes/{dishId}",
            new { name = "Paneer Tikka (8 pc)", price = 260m, category = "Starter" })).ReadAsync<DishResponse>();

        Assert.Equal(("Paneer Tikka (8 pc)", 260m), (edited.Name, edited.Price));
        Assert.Equal(edited, Assert.Single((await MenuAsync(restaurantId)).Items));
    }

    [Fact]
    public async Task Edit_DishThroughAnotherRestaurant_Returns404()
    {
        var dishId = await _client.CreateDishAsync(await _client.CreateRestaurantAsync(), 220m);
        var otherRestaurantId = await _client.CreateRestaurantAsync();

        var response = await _client.PutAsJsonAsync($"/api/restaurants/{otherRestaurantId}/dishes/{dishId}",
            new { name = "Hijacked", price = 1m, category = "Starter" });

        await response.ProblemAsync(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task SwitchOff_Dish_StaysOnTheMenuButIsNotCounted()
    {
        var restaurantId = await _client.CreateRestaurantAsync();
        await _client.CreateDishAsync(restaurantId, 100m, "Soup");
        await _client.CreateDishAsync(restaurantId, 200m, "Tikka", available: false);

        var restaurant = await (await _client.GetAsync($"/api/restaurants/{restaurantId}")).ReadAsync<RestaurantDetailsResponse>();

        Assert.Equal(1, restaurant.AvailableDishes);
        Assert.Equal(2, (await MenuAsync(restaurantId)).TotalItems);
        Assert.Equal("Soup", Assert.Single((await MenuAsync(restaurantId, "availableOnly=true")).Items).Name);
    }

    [Fact]
    public async Task Menu_CategoryMaxPriceAndSort_WorkTogether()
    {
        var restaurantId = await _client.CreateRestaurantAsync();
        await _client.CreateDishAsync(restaurantId, 300m, "Biryani", DishCategory.MainCourse);
        await _client.CreateDishAsync(restaurantId, 180m, "Dal", DishCategory.MainCourse);
        await _client.CreateDishAsync(restaurantId, 301m, "Thali", DishCategory.MainCourse);
        await _client.CreateDishAsync(restaurantId, 60m, "Lassi", DishCategory.Beverage);

        var menu = await MenuAsync(restaurantId, "category=MainCourse&maxPrice=300&sortBy=price&sortDirection=desc");

        Assert.Equal(["Biryani", "Dal"], menu.Items.Select(d => d.Name));
    }

    [Fact]
    public async Task Vegetarian_IsSavedEditedAndFiltered()
    {
        var restaurantId = await _client.CreateRestaurantAsync();
        var plain = await _client.CreateDishAsync(restaurantId, 100m, "Not marked");
        await (await _client.PostAsJsonAsync($"/api/restaurants/{restaurantId}/dishes",
            new { name = "Dal", price = 180m, category = "MainCourse", isVegetarian = true })).ShouldBeAsync(HttpStatusCode.Created);

        Assert.Equal([true, false], (await MenuAsync(restaurantId, "sortBy=name")).Items.Select(d => d.IsVegetarian));
        Assert.Equal("Dal", Assert.Single((await MenuAsync(restaurantId, "vegetarianOnly=true")).Items).Name);

        await (await _client.PutAsJsonAsync($"/api/restaurants/{restaurantId}/dishes/{plain}",
            new { name = "Now marked", price = 100m, category = "Starter", isVegetarian = true })).ShouldBeAsync(HttpStatusCode.OK);
        Assert.Equal(2, (await MenuAsync(restaurantId, "vegetarianOnly=true")).TotalItems);
    }

    [Theory]
    [InlineData("sortBy=category", "SortBy")]
    [InlineData("sortDirection=DESC", "SortDirection")]
    [InlineData("category=Snack", "Category")]
    [InlineData("maxPrice=-1", "MaxPrice")]
    public async Task Menu_BadQuery_Returns400NamingTheField(string query, string field)
    {
        var problem = await (await _client.GetAsync($"/api/restaurants/1/dishes?{query}")).ProblemAsync(HttpStatusCode.BadRequest);

        Assert.True(problem.HasErrorFor(field));
    }

    [Fact]
    public async Task Menu_UnknownRestaurant_Returns404()
    {
        await (await _client.GetAsync("/api/restaurants/999999/dishes")).ProblemAsync(HttpStatusCode.NotFound);
    }

    private async Task<PagedResult<DishResponse>> MenuAsync(int restaurantId, string query = "") =>
        await (await _client.GetAsync($"/api/restaurants/{restaurantId}/dishes?{query}")).ReadAsync<PagedResult<DishResponse>>();
}
