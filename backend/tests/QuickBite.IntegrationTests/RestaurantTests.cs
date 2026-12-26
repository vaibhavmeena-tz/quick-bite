using System.Net;
using System.Net.Http.Json;
using QuickBite.Application.Common;
using QuickBite.Application.Restaurants;

namespace QuickBite.IntegrationTests;

[Collection(ApiCollection.Name)]
public class RestaurantTests(QuickBiteApi api)
{
    private readonly HttpClient _client = api.CreateClient();

    [Fact]
    public async Task Onboard_ValidRestaurant_Returns201WithAWorkingLocation()
    {
        var response = await _client.PostAsJsonAsync("/api/restaurants", new { name = "Spice Route", city = "Pune", isOpen = true });

        var created = await response.ReadAsync<RestaurantResponse>(HttpStatusCode.Created);
        Assert.False(created.IsOpen); // the caller tried to set it, and could not

        var fetched = await (await _client.GetAsync(response.Headers.Location)).ReadAsync<RestaurantDetailsResponse>();
        Assert.Equal("Spice Route", fetched.Name);
        Assert.Equal(0, fetched.AvailableDishes);
    }

    [Fact]
    public async Task Onboard_MissingFields_Returns400NamingBoth()
    {
        var response = await _client.PostAsJsonAsync("/api/restaurants", new { });

        var problem = await response.ProblemAsync(HttpStatusCode.BadRequest);
        Assert.True(problem.HasErrorFor("Name"));
        Assert.True(problem.HasErrorFor("City"));
    }

    [Fact]
    public async Task Onboard_NameOf101Characters_Returns400()
    {
        var response = await _client.PostAsJsonAsync("/api/restaurants", new { name = new string('a', 101), city = "Pune" });

        await response.ProblemAsync(HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task Get_UnknownRestaurant_Returns404()
    {
        var problem = await (await _client.GetAsync("/api/restaurants/999999")).ProblemAsync(HttpStatusCode.NotFound);

        Assert.Equal("Restaurant 999999 was not found.", problem.Detail());
    }

    [Fact]
    public async Task Browse_ByCityAndOpenOnly_FiltersSortsAndCountsTheTotal()
    {
        var city = await SeedCityAsync(("Cafe C", true), ("Cafe A", true), ("Cafe B", true), ("Cafe D", false));

        var page = await BrowseAsync($"city={city.ToUpperInvariant()}&openOnly=true&sortBy=name&sortDirection=desc&pageSize=2");

        Assert.Equal(["Cafe C", "Cafe B"], page.Items.Select(r => r.Name));
        Assert.Equal((3, 2), (page.TotalItems, page.TotalPages));

        var last = await BrowseAsync($"city={city}&openOnly=true&sortDirection=desc&pageSize=2&page=2");
        Assert.Equal("Cafe A", Assert.Single(last.Items).Name);
    }

    [Fact]
    public async Task Browse_WithoutOpenOnly_StillShowsClosedRestaurants()
    {
        var city = await SeedCityAsync(("Open", true), ("Closed", false));

        var page = await BrowseAsync($"city={city}&sortBy=joinedAt");

        Assert.Equal(["Open", "Closed"], page.Items.Select(r => r.Name));
    }

    [Fact]
    public async Task Browse_CityNobodyIsIn_ReturnsAnEmptyPage()
    {
        var page = await BrowseAsync("city=Atlantis");

        Assert.Empty(page.Items);
        Assert.Equal((0, 0), (page.TotalItems, page.TotalPages));
    }

    [Theory]
    [InlineData("sortBy=city", "SortBy")]
    [InlineData("sortDirection=up", "SortDirection")]
    [InlineData("page=0", "Page")]
    [InlineData("pageSize=101", "PageSize")]
    public async Task Browse_BadQuery_Returns400NamingTheField(string query, string field)
    {
        var problem = await (await _client.GetAsync($"/api/restaurants?{query}")).ProblemAsync(HttpStatusCode.BadRequest);

        Assert.True(problem.HasErrorFor(field));
    }

    [Fact]
    public async Task SetAvailability_MissingValueOrUnknownRestaurant_IsRefused()
    {
        var missing = await _client.PatchAsJsonAsync("/api/restaurants/1/availability", new { });
        await missing.ProblemAsync(HttpStatusCode.BadRequest);

        var unknown = await _client.PatchAsJsonAsync("/api/restaurants/999999/availability", new { isOpen = true });
        await unknown.ProblemAsync(HttpStatusCode.NotFound);
    }

    /// <summary>Creates restaurants in a city no other test uses, and returns the city.</summary>
    private async Task<string> SeedCityAsync(params (string Name, bool Open)[] restaurants)
    {
        var city = $"City-{Guid.NewGuid():N}";
        foreach (var (name, open) in restaurants)
        {
            var created = await (await _client.PostAsJsonAsync("/api/restaurants", new { name, city }))
                .ReadAsync<RestaurantResponse>(HttpStatusCode.Created);
            if (open)
                await (await _client.PatchAsJsonAsync($"/api/restaurants/{created.Id}/availability", new { isOpen = true }))
                    .ShouldBeAsync(HttpStatusCode.NoContent);
        }
        return city;
    }

    private async Task<PagedResult<RestaurantResponse>> BrowseAsync(string query) =>
        await (await _client.GetAsync($"/api/restaurants?{query}")).ReadAsync<PagedResult<RestaurantResponse>>();
}
