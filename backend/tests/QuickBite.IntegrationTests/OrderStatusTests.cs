using System.Net;
using System.Net.Http.Json;
using Microsoft.EntityFrameworkCore;
using QuickBite.Application.Common;
using QuickBite.Application.Orders;
using QuickBite.Domain.Common;
using QuickBite.Domain.Orders;

namespace QuickBite.IntegrationTests;

[Collection(ApiCollection.Name)]
public class OrderStatusTests(QuickBiteApi api)
{
    private readonly HttpClient _client = api.CreateClient();

    [Fact]
    public async Task Order_WalksFromPlacedToDeliveredAndThenStops()
    {
        var order = await _client.CreateOrderAsync();

        foreach (var next in new[] { "Preparing", "OutForDelivery", "Delivered" })
        {
            await (await MoveAsync(order.Id, next)).ShouldBeAsync(HttpStatusCode.NoContent);
            Assert.Equal(next, (await ViewAsync(order.Id)).Status.ToString());
        }

        Assert.True((await ViewAsync(order.Id)).StatusChangedAt > order.PlacedAt);
        Assert.Contains("final", (await (await MoveAsync(order.Id, "Preparing")).ProblemAsync(HttpStatusCode.Conflict)).Detail());
    }

    [Fact]
    public async Task Move_SkippingAStep_Returns409AndChangesNothing()
    {
        var order = await _client.CreateOrderAsync();

        var problem = await (await MoveAsync(order.Id, "Delivered")).ProblemAsync(HttpStatusCode.Conflict);

        Assert.Contains("can only move to Preparing", problem.Detail());
        Assert.Equal(OrderStatus.Placed, (await ViewAsync(order.Id)).Status);
    }

    [Theory]
    [InlineData("Cancelled")]
    [InlineData("Eaten")]
    [InlineData(null)]
    public async Task Move_ToSomethingThatIsNotAStep_Returns400(string? status)
    {
        await (await MoveAsync(1, status)).ProblemAsync(HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task Cancel_PlacedOrder_IsKeptInHistoryAsCancelled()
    {
        var order = await _client.CreateOrderAsync();

        await (await CancelAsync(order.Id)).ShouldBeAsync(HttpStatusCode.NoContent);

        var later = await ViewAsync(order.Id);
        Assert.Equal((OrderStatus.Cancelled, 360m), (later.Status, later.Total));
        Assert.Equal(("Ordered by mistake", later.StatusChangedAt), (later.CancellationReason, later.CancelledAt));
    }

    [Theory]
    [InlineData("""{ }""")]
    [InlineData("""{ "reason": "   " }""")]
    [InlineData(null)]
    public async Task Cancel_WithoutAReason_Returns400AndChangesNothing(string? json)
    {
        var order = await _client.CreateOrderAsync();

        var response = await _client.PostAsync($"/api/orders/{order.Id}/cancel",
            new StringContent(json ?? $$"""{ "reason": "{{new string('a', 251)}}" }""", System.Text.Encoding.UTF8, "application/json"));

        Assert.True((await response.ProblemAsync(HttpStatusCode.BadRequest)).HasErrorFor("Reason"));
        Assert.Equal((OrderStatus.Placed, null), ((await ViewAsync(order.Id)).Status, (await ViewAsync(order.Id)).CancelledAt));
    }

    [Fact]
    public async Task Cancel_WithoutAnyBody_Returns400()
    {
        var order = await _client.CreateOrderAsync();

        await (await _client.PostAsync($"/api/orders/{order.Id}/cancel", null)).ProblemAsync(HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task Cancel_OnceTheKitchenHasStarted_Returns409SayingWhy()
    {
        var order = await _client.CreateOrderAsync();
        await (await MoveAsync(order.Id, "Preparing")).ShouldBeAsync(HttpStatusCode.NoContent);

        var problem = await (await CancelAsync(order.Id)).ProblemAsync(HttpStatusCode.Conflict);

        Assert.Equal($"Order {order.Id} is Preparing. Only a Placed order can be cancelled.", problem.Detail());
    }

    [Fact]
    public async Task ClosingTheRestaurant_DoesNotStopOrdersAlreadyPlaced()
    {
        var order = await _client.CreateOrderAsync();
        await (await _client.PatchAsJsonAsync($"/api/restaurants/{order.RestaurantId}/availability", new { isOpen = false }))
            .ShouldBeAsync(HttpStatusCode.NoContent);

        await (await MoveAsync(order.Id, "Preparing")).ShouldBeAsync(HttpStatusCode.NoContent);
    }

    [Fact]
    public async Task UnknownOrder_Returns404()
    {
        await (await MoveAsync(999999, "Preparing")).ProblemAsync(HttpStatusCode.NotFound);
        await (await CancelAsync(999999)).ProblemAsync(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task CustomerCancelsWhileKitchenAccepts_OnlyOneOfThemWins()
    {
        for (var attempt = 0; attempt < 10; attempt++)
        {
            var order = await _client.CreateOrderAsync();

            var responses = await Task.WhenAll(CancelAsync(order.Id), MoveAsync(order.Id, "Preparing"));

            Assert.Single(responses, r => r.StatusCode == HttpStatusCode.NoContent);
            Assert.Single(responses, r => r.StatusCode == HttpStatusCode.Conflict);
        }
    }

    /// <summary>The race above, but with the timing fixed: both load the order before either one saves.</summary>
    [Fact]
    public async Task Save_BasedOnAnOldCopyOfTheOrder_IsRefused()
    {
        var id = (await _client.CreateOrderAsync()).Id;

        await api.WithDbAsync(kitchen => api.WithDbAsync(async customer =>
        {
            (await kitchen.Orders.SingleAsync(o => o.Id == id)).MoveTo(OrderStatus.Preparing, DateTimeOffset.UtcNow);
            (await customer.Orders.SingleAsync(o => o.Id == id)).Cancel("Ordered by mistake", DateTimeOffset.UtcNow);

            await ((IUnitOfWork)kitchen).SaveChangesAsync(CancellationToken.None);
            await Assert.ThrowsAsync<ConflictException>(() => ((IUnitOfWork)customer).SaveChangesAsync(CancellationToken.None));
        }));

        Assert.Equal(OrderStatus.Preparing, (await ViewAsync(id)).Status);
    }

    private Task<HttpResponseMessage> MoveAsync(int id, string? status) =>
        _client.PatchAsJsonAsync($"/api/orders/{id}/status", new { status });

    private Task<HttpResponseMessage> CancelAsync(int id) => 
        _client.PostAsJsonAsync($"/api/orders/{id}/cancel", new { reason = "Ordered by mistake" });

    private async Task<OrderResponse> ViewAsync(int id) =>
        await (await _client.GetAsync($"/api/orders/{id}")).ReadAsync<OrderResponse>();
}
