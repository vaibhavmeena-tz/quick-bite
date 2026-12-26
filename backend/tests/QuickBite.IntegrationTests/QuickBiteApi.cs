using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using QuickBite.Infrastructure.Persistence;
using Testcontainers.PostgreSql;

namespace QuickBite.IntegrationTests;

/// <summary>
/// Runs the real API in memory against a real, throwaway PostgreSQL.
/// Only the connection string differs from production. Docker must be running.
/// </summary>
public sealed class QuickBiteApi : WebApplicationFactory<Program>, IAsyncLifetime
{
    private readonly PostgreSqlContainer _postgres = new PostgreSqlBuilder("postgres:17").Build();

    public string ConnectionString => _postgres.GetConnectionString();

    public async Task InitializeAsync()
    {
        await _postgres.StartAsync();
        await WithDbAsync(db => db.Database.MigrateAsync());
    }

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Testing"); // not Development, so no sample data gets in the way
        builder.UseSetting("ConnectionStrings:QuickBite", ConnectionString);
    }

    public async Task WithDbAsync(Func<QuickBiteDbContext, Task> action)
    {
        await using var scope = Services.CreateAsyncScope();
        await action(scope.ServiceProvider.GetRequiredService<QuickBiteDbContext>());
    }

    async Task IAsyncLifetime.DisposeAsync()
    {
        await base.DisposeAsync();
        await _postgres.DisposeAsync();
    }
}

/// <summary>One API and one database for all test classes. Each test creates its own data.</summary>
[CollectionDefinition(Name)]
public sealed class ApiCollection : ICollectionFixture<QuickBiteApi>
{
    public const string Name = "api";
}
