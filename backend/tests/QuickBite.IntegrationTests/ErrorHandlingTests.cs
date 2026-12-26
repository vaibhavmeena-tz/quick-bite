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
