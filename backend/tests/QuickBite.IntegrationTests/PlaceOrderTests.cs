using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.AspNetCore.TestHost;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Npgsql;
using QuickBite.Application.Orders;
using QuickBite.Domain.Orders;
using QuickBite.Infrastructure.Persistence;

namespace QuickBite.IntegrationTests;

[Collection(ApiCollection.Name)]
public class PlaceOrderTests(QuickBiteApi api)
{
    private readonly HttpClient _client = api.CreateClient();

    [Fact]
    public async Task Place_ValidOrder_Returns201WithTheFullBill()
    {
        var restaurantId = await _client.CreateRestaurantAsync();
        var tikka = await _client.CreateDishAsync(restaurantId, 130m, "Paneer Tikka");
        var lassi = await _client.CreateDishAsync(restaurantId, 60m, "Lassi");

        var response = await _client.PostOrderAsync(await _client.CreateCustomerAsync(), restaurantId, (tikka, 2), (lassi, 1));

        var order = await response.ReadAsync<OrderResponse>(HttpStatusCode.Created);
        Assert.Equal((320m, 40m, 360m), (order.Subtotal, order.DeliveryFee, order.Total));
        Assert.Equal((OrderStatus.Placed, "Spice Route", "Asha Rao"), (order.Status, order.RestaurantName, order.CustomerName));
        Assert.Equal(
            [new OrderLineResponse(tikka, "Paneer Tikka", 130m, 2, 260m), new OrderLineResponse(lassi, "Lassi", 60m, 1, 60m)],
            order.Lines);

        await (await _client.GetAsync(response.Headers.Location)).ShouldBeAsync(HttpStatusCode.OK);
    }

    [Fact]
    public async Task View_AfterDishIsRepricedRenamedAndSwitchedOff_StillShowsTheOriginalBill()
    {
        var order = await _client.CreateOrderAsync();
        var dishUrl = $"/api/restaurants/{order.RestaurantId}/dishes/{order.Lines[0].DishId}";

        await (await _client.PutAsJsonAsync(dishUrl, new { name = "Renamed", price = 999m, category = "Dessert" })).ShouldBeAsync(HttpStatusCode.OK);
        await (await _client.PatchAsJsonAsync($"{dishUrl}/availability", new { isAvailable = false })).ShouldBeAsync(HttpStatusCode.NoContent);

        var later = await (await _client.GetAsync($"/api/orders/{order.Id}")).ReadAsync<OrderResponse>();
        Assert.Equal(("Paneer Tikka", 320m, 360m), (later.Lines[0].DishName, later.Lines[0].UnitPrice, later.Total));
    }

    [Fact]
    public async Task Place_UnknownCustomerOrRestaurant_Returns404()
    {
        var restaurantId = await _client.CreateRestaurantAsync();
        var dishId = await _client.CreateDishAsync(restaurantId, 100m);

        var noCustomer = await (await _client.PostOrderAsync(999999, restaurantId, (dishId, 1))).ProblemAsync(HttpStatusCode.NotFound);
        Assert.Equal("Customer 999999 was not found.", noCustomer.Detail());

        var noRestaurant = await (await _client.PostOrderAsync(await _client.CreateCustomerAsync(), 999999, (dishId, 1)))
            .ProblemAsync(HttpStatusCode.NotFound);
        Assert.Equal("Restaurant 999999 was not found.", noRestaurant.Detail());
    }

    [Fact]
    public async Task Place_ClosedRestaurant_Returns422AndSavesNothing()
    {
        var restaurantId = await _client.CreateRestaurantAsync(open: false);
        var dishId = await _client.CreateDishAsync(restaurantId, 100m);

        var problem = await (await _client.PostOrderAsync(await _client.CreateCustomerAsync(), restaurantId, (dishId, 1)))
            .ProblemAsync(HttpStatusCode.UnprocessableEntity);

        Assert.Contains("closed", problem.Detail());
        await AssertNoOrdersAsync(restaurantId);
    }

    [Fact]
    public async Task Place_DishesThatCannotBeOrdered_Returns422NamingEachAndSavesNothing()
    {
        var restaurantId = await _client.CreateRestaurantAsync();
        var fine = await _client.CreateDishAsync(restaurantId, 100m, "Soup");
        var switchedOff = await _client.CreateDishAsync(restaurantId, 100m, "Lassi", available: false);
        var elsewhere = await _client.CreateDishAsync(await _client.CreateRestaurantAsync(), 100m, "Pizza");

        var problem = await (await _client.PostOrderAsync(
                await _client.CreateCustomerAsync(), restaurantId, (fine, 1), (switchedOff, 1), (elsewhere, 1), (999999, 1)))
            .ProblemAsync(HttpStatusCode.UnprocessableEntity);

        var problems = problem.GetProperty("problems").EnumerateArray().Select(p => p.GetString()!).ToList();
        Assert.Equal(3, problems.Count);
        Assert.StartsWith("Lassi", problems[0]);
        Assert.StartsWith("Pizza", problems[1]);
        Assert.StartsWith("Dish 999999", problems[2]);
        await AssertNoOrdersAsync(restaurantId);
    }

    [Theory]
    [InlineData("""{ "restaurantId": 1, "items": [{ "dishId": 1, "quantity": 1 }] }""", "CustomerId")]
    [InlineData("""{ "customerId": 1, "items": [{ "dishId": 1, "quantity": 1 }] }""", "RestaurantId")]
    [InlineData("""{ "customerId": 1, "restaurantId": 1 }""", "Items")]
    [InlineData("""{ "customerId": 1, "restaurantId": 1, "items": null }""", "Items")]
    [InlineData("""{ "customerId": 1, "restaurantId": 1, "items": [] }""", "Items")]
    [InlineData("""{ "customerId": 1, "restaurantId": 1, "items": [null] }""", "Items")]
    [InlineData("""{ "customerId": 1, "restaurantId": 1, "items": [{ "quantity": 1 }] }""", "DishId")]
    [InlineData("""{ "customerId": 1, "restaurantId": 1, "items": [{ "dishId": 1, "quantity": 0 }] }""", "Quantity")]
    [InlineData("""{ "customerId": 1, "restaurantId": 1, "items": [{ "dishId": 1, "quantity": 11 }] }""", "Quantity")]
    [InlineData("""{ "customerId": 1, "restaurantId": 1, "items": [{ "dishId": 1, "quantity": 1 }, { "dishId": 1, "quantity": 2 }] }""", "Items")]
    public async Task Place_InvalidRequest_Returns400NamingTheField(string json, string field)
    {
        var response = await _client.PostAsync("/api/orders", new StringContent(json, System.Text.Encoding.UTF8, "application/json"));

        var problem = await response.ProblemAsync(HttpStatusCode.BadRequest);
        Assert.True(problem.HasErrorFor(field), problem.ToString());
    }

    [Fact]
    public async Task Place_TwentyDishesIsFineTwentyOneIsNot()
    {
        var restaurantId = await _client.CreateRestaurantAsync();
        var customerId = await _client.CreateCustomerAsync();
        var dishes = new List<(int, int)>();
        for (var i = 0; i < 20; i++)
            dishes.Add((await _client.CreateDishAsync(restaurantId, 10m, $"Dish {i}"), 1));

        await (await _client.PostOrderAsync(customerId, restaurantId, [.. dishes])).ShouldBeAsync(HttpStatusCode.Created);
        await (await _client.PostOrderAsync(customerId, restaurantId, [.. dishes, (999999, 1)])).ProblemAsync(HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task View_UsesTheSameNumberOfQueriesForOneDishAsForTwenty()
    {
        var restaurantId = await _client.CreateRestaurantAsync();
        var customerId = await _client.CreateCustomerAsync();
        var dishes = new List<(int, int)>();
        for (var i = 0; i < 20; i++)
            dishes.Add((await _client.CreateDishAsync(restaurantId, 10m), 1));
        var small = await (await _client.PostOrderAsync(customerId, restaurantId, dishes[0])).ReadAsync<OrderResponse>(HttpStatusCode.Created);
        var large = await (await _client.PostOrderAsync(customerId, restaurantId, [.. dishes])).ReadAsync<OrderResponse>(HttpStatusCode.Created);

        Assert.Equal(1, await CountQueriesAsync($"/api/orders/{small.Id}"));
        Assert.Equal(1, await CountQueriesAsync($"/api/orders/{large.Id}"));
    }

    [Fact]
    public async Task View_UnknownOrder_Returns404()
    {
        await (await _client.GetAsync("/api/orders/999999")).ProblemAsync(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task Database_RefusesToDeleteARestaurantOrCustomerWithOrders()
    {
        var order = await _client.CreateOrderAsync();

        await api.WithDbAsync(async db =>
        {
            await Assert.ThrowsAsync<PostgresException>(() => db.Restaurants.Where(r => r.Id == order.RestaurantId).ExecuteDeleteAsync());
            await Assert.ThrowsAsync<PostgresException>(() => db.Customers.Where(c => c.Id == order.CustomerId).ExecuteDeleteAsync());
            Assert.True(await db.Orders.AnyAsync(o => o.Id == order.Id));
        });
    }

    private Task AssertNoOrdersAsync(int restaurantId) =>
        api.WithDbAsync(async db => Assert.False(await db.Orders.AnyAsync(o => o.RestaurantId == restaurantId)));

    private async Task<int> CountQueriesAsync(string url)
    {
        var counter = new SqlCounter();
        await using var counted = api.WithWebHostBuilder(builder => builder.ConfigureTestServices(services =>
            services.ConfigureDbContext<QuickBiteDbContext>(options => options.AddInterceptors(counter))));

        await (await counted.CreateClient().GetAsync(url)).ShouldBeAsync(HttpStatusCode.OK);
        return counter.Count;
    }
}
