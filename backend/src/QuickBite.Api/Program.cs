using System.Text.Json.Serialization;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using QuickBite.Api.Configuration;
using QuickBite.Api.ErrorHandling;
using QuickBite.Application;
using QuickBite.Domain.Orders;
using QuickBite.Infrastructure;
using QuickBite.Infrastructure.Persistence;
using Scalar.AspNetCore;

var builder = WebApplication.CreateBuilder(args);

// ---- What the app is made of ----
var connectionString = builder.Configuration.GetConnectionString("QuickBite")
    ?? throw new InvalidOperationException(
        "Connection string 'QuickBite' is missing. Locally, run in the Development environment. " +
        "On a server, set the environment variable ConnectionStrings__QuickBite.");

builder.Services.AddApplication();
builder.Services.AddInfrastructure(connectionString);

builder.Services.AddOptions<DeliveryFeeOptions>()
    .BindConfiguration(DeliveryFeeOptions.Section)
    .ValidateDataAnnotations()
    .ValidateOnStart();
builder.Services.AddSingleton(services =>
{
    var fee = services.GetRequiredService<IOptions<DeliveryFeeOptions>>().Value;
    return new DeliveryFeePolicy(fee.Amount!.Value, fee.FreeFrom!.Value);
});

builder.Services.AddControllers().AddJsonOptions(options =>
{
    // "MainCourse" in JSON, never 1. Numbers would change meaning if the enum were reordered.
    options.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter(allowIntegerValues: false));
    // A price is the number 220, not the text "220".
    options.JsonSerializerOptions.NumberHandling = JsonNumberHandling.Strict;
});
builder.Services.AddProblemDetails();
builder.Services.AddExceptionHandler<GlobalExceptionHandler>();
builder.Services.AddOpenApi();

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    using var scope = app.Services.CreateScope();
    var db = scope.ServiceProvider.GetRequiredService<QuickBiteDbContext>();
    await db.Database.MigrateAsync();
    await SampleData.AddIfEmptyAsync(db);
}

// ---- The road every request travels, top to bottom ----
app.UseExceptionHandler(); // first, so it sees errors from everything below
app.UseStatusCodePages();  // an unknown URL also answers with ProblemDetails

app.MapOpenApi();
app.MapScalarApiReference();
app.MapControllers();
app.Run();
