using System.Net;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using QuickBite.Application.Customers;

namespace QuickBite.IntegrationTests;

[Collection(ApiCollection.Name)]
public class ErrorHandlingTests(QuickBiteApi api)
{
    [Fact]
    public async Task Bug_Returns500WithoutLeakingDetails()
    {
        await using var broken = api.WithWebHostBuilder(builder => builder.ConfigureTestServices(services =>
            services.AddScoped<ICustomerQueries, BrokenQueries>()));

        var problem = await (await broken.CreateClient().GetAsync("/api/customers/1")).ProblemAsync(HttpStatusCode.InternalServerError);

        Assert.DoesNotContain("secret", problem.ToString());
        Assert.True(problem.TryGetProperty("traceId", out _)); // the link between this reply and our log
    }

    /// <summary>JSON can carry a null character, PostgreSQL text cannot. The caller's mistake, so never a 500.</summary>
    [Theory]
    [InlineData("/api/restaurants", """{ "name": "a\u0000b", "city": "Pune" }""", "Name")]
    [InlineData("/api/restaurants", """{ "name": "a", "city": "a\u0000b" }""", "City")]
    [InlineData("/api/restaurants/1/dishes", """{ "name": "a\u0000b", "price": 1, "category": "Starter" }""", "Name")]
    [InlineData("/api/restaurants/1/dishes", """{ "name": "a", "description": "a\u0000b", "price": 1, "category": "Starter" }""", "Description")]
    [InlineData("/api/customers", """{ "fullName": "a\u0000b", "email": "a@b.com", "phone": "9876543210" }""", "FullName")]
    [InlineData("/api/customers", """{ "fullName": "a", "email": "a\u0000b@b.com", "phone": "9876543210" }""", "Email")]
    [InlineData("/api/orders/1/cancel", """{ "reason": "a\u0000b" }""", "Reason")]
    public async Task NullCharacterInText_Returns400NamingTheField(string url, string json, string field)
    {
        var response = await api.CreateClient().PostAsync(url, new StringContent(json, System.Text.Encoding.UTF8, "application/json"));

        Assert.True((await response.ProblemAsync(HttpStatusCode.BadRequest)).HasErrorFor(field));
    }

    [Fact]
    public async Task NullCharacterInAFilter_Returns400()
    {
        await (await api.CreateClient().GetAsync("/api/restaurants?city=a%00b")).ProblemAsync(HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task UnknownUrl_UsesTheSameErrorShape()
    {
        await (await api.CreateClient().GetAsync("/api/nothing-here")).ProblemAsync(HttpStatusCode.NotFound);
    }

    private sealed class BrokenQueries : ICustomerQueries
    {
        public Task<CustomerResponse> GetAsync(int id, CancellationToken ct) =>
            throw new InvalidOperationException("secret connection details");
    }
}
