using System.Net;
using System.Net.Http.Json;
using Microsoft.EntityFrameworkCore;
using QuickBite.Application.Common;
using QuickBite.Application.Customers;
using QuickBite.Domain.Common;
using QuickBite.Domain.Customers;

namespace QuickBite.IntegrationTests;

[Collection(ApiCollection.Name)]
public class CustomerTests(QuickBiteApi api)
{
    private readonly HttpClient _client = api.CreateClient();

    [Fact]
    public async Task SignUp_ValidCustomer_Returns201WithAWorkingLocation()
    {
        var response = await SignUpAsync(NewEmail());

        var created = await response.ReadAsync<CustomerResponse>(HttpStatusCode.Created);
        var fetched = await (await _client.GetAsync(response.Headers.Location)).ReadAsync<CustomerResponse>();
        Assert.Equal((created.Id, created.Email), (fetched.Id, fetched.Email));
    }

    [Theory]
    [InlineData("", "a@example.com", "9876543210", "FullName")]
    [InlineData("Asha Rao", "asha-at-example.com", "9876543210", "Email")]
    [InlineData("Asha Rao", "asha@example", "9876543210", "Email")]
    [InlineData("Asha Rao", "a@example.com", "98765", "Phone")]
    [InlineData("Asha Rao", "a@example.com", "+919876543", "Phone")]
    public async Task SignUp_InvalidField_Returns400NamingIt(string fullName, string email, string phone, string field)
    {
        var response = await _client.PostAsJsonAsync("/api/customers", new { fullName, email, phone });

        Assert.True((await response.ProblemAsync(HttpStatusCode.BadRequest)).HasErrorFor(field));
    }

    [Fact]
    public async Task SignUp_SameEmailInOtherLetterCase_Returns409()
    {
        var email = NewEmail();
        await (await SignUpAsync(email)).ShouldBeAsync(HttpStatusCode.Created);

        var problem = await (await SignUpAsync(email.ToUpperInvariant())).ProblemAsync(HttpStatusCode.Conflict);

        Assert.Equal("This email is already registered.", problem.Detail());
    }

    [Fact]
    public async Task SignUp_SameEmailManyTimesAtOnce_CreatesExactlyOneCustomer()
    {
        var email = NewEmail();

        var responses = await Task.WhenAll(Enumerable.Range(0, 8).Select(_ => SignUpAsync(email)));

        Assert.Single(responses, r => r.StatusCode == HttpStatusCode.Created);
        Assert.Equal(7, responses.Count(r => r.StatusCode == HttpStatusCode.Conflict));
        await api.WithDbAsync(async db => Assert.Equal(1, await db.Customers.CountAsync(c => c.Email == email)));
    }

    /// <summary>Skips the friendly check on purpose, to prove the unique index alone is enough.</summary>
    [Fact]
    public async Task Save_DuplicateEmail_IsStoppedByTheDatabase()
    {
        var email = NewEmail();
        await (await SignUpAsync(email)).ShouldBeAsync(HttpStatusCode.Created);

        await api.WithDbAsync(async db =>
        {
            db.Customers.Add(Customer.SignUp("Asha Rao", email, "9876543210", DateTimeOffset.UtcNow));
            await Assert.ThrowsAsync<ConflictException>(() => ((IUnitOfWork)db).SaveChangesAsync(CancellationToken.None));
        });
    }

    [Fact]
    public async Task Get_UnknownCustomer_Returns404()
    {
        await (await _client.GetAsync("/api/customers/999999")).ProblemAsync(HttpStatusCode.NotFound);
    }

    private static string NewEmail() => $"asha-{Guid.NewGuid():N}@example.com";

    private Task<HttpResponseMessage> SignUpAsync(string email) =>
        _client.PostAsJsonAsync("/api/customers", new { fullName = "Asha Rao", email, phone = "9876543210" });
}
