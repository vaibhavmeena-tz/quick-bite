using System.Net;
using System.Net.Http.Json;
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
}
