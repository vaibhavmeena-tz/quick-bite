using System.Net;
using QuickBite.Application.Common;
using QuickBite.Application.Orders;
using QuickBite.Domain.Orders;

namespace QuickBite.IntegrationTests;

[Collection(ApiCollection.Name)]
public class OrderHistoryTests(QuickBiteApi api)
{
    private readonly HttpClient _client = api.CreateClient();

    [Fact]
    public async Task History_ShowsOnlyThisCustomersOrdersNewestFirstInPages()
    {
        var restaurantId = await _client.CreateRestaurantAsync();
        var soup = await _client.CreateDishAsync(restaurantId, 100m, "Soup");
        var tikka = await _client.CreateDishAsync(restaurantId, 300m, "Tikka");
        var customerId = await _client.CreateCustomerAsync();
        await _client.CreateOrderAsync(); // somebody else's

        var first = await PlaceAsync(customerId, restaurantId, (soup, 5));
        var second = await PlaceAsync(customerId, restaurantId, (soup, 1), (tikka, 1));
        var third = await PlaceAsync(customerId, restaurantId, (tikka, 1));

        var page = await HistoryAsync(customerId, "pageSize=2");
        Assert.Equal([third, second], page.Items.Select(o => o.Id));
        Assert.Equal((3, 2), (page.TotalItems, page.TotalPages));
        Assert.Equal(("Spice Route", 2, 440m), (page.Items[1].RestaurantName, page.Items[1].DishCount, page.Items[1].Total));

        Assert.Equal(first, Assert.Single((await HistoryAsync(customerId, "pageSize=2&page=2")).Items).Id);
    }

    [Fact]
    public async Task History_FilteredByStatus_ShowsOnlyThatStatus()
    {
        var order = await _client.CreateOrderAsync();

        Assert.Single((await HistoryAsync(order.CustomerId, "status=Placed")).Items);
        Assert.Empty((await HistoryAsync(order.CustomerId, "status=Delivered")).Items);
    }

    [Fact]
    public async Task History_NoOrdersIsAnEmptyListButUnknownCustomerIs404()
    {
        Assert.Empty((await HistoryAsync(await _client.CreateCustomerAsync())).Items);

        await (await _client.GetAsync("/api/customers/999999/orders")).ProblemAsync(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task History_UnknownStatus_Returns400()
    {
        await (await _client.GetAsync("/api/customers/1/orders?status=Lost")).ProblemAsync(HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task RestaurantOrders_ShowOnlyThatRestaurantsOrders()
    {
        var order = await _client.CreateOrderAsync();
        await _client.CreateOrderAsync(); // at another restaurant

        var page = await (await _client.GetAsync($"/api/restaurants/{order.RestaurantId}/orders?status=Placed"))
            .ReadAsync<PagedResult<OrderSummaryResponse>>();

        Assert.Equal(order.Id, Assert.Single(page.Items).Id);
        await (await _client.GetAsync("/api/restaurants/999999/orders")).ProblemAsync(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task DeliveryFee_ShowsTheConfiguredAmounts()
    {
        var fee = await (await _client.GetAsync("/api/delivery-fee")).ReadAsync<DeliveryFeePolicy>();

        Assert.Equal(new DeliveryFeePolicy(40m, 500m), fee);
    }

    private async Task<int> PlaceAsync(int customerId, int restaurantId, params (int, int)[] items) =>
        (await (await _client.PostOrderAsync(customerId, restaurantId, items)).ReadAsync<OrderResponse>(HttpStatusCode.Created)).Id;

    private async Task<PagedResult<OrderSummaryResponse>> HistoryAsync(int customerId, string query = "") =>
        await (await _client.GetAsync($"/api/customers/{customerId}/orders?{query}")).ReadAsync<PagedResult<OrderSummaryResponse>>();
}
