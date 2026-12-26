using Microsoft.AspNetCore.Mvc;
using QuickBite.Application.Common;
using QuickBite.Application.Orders;
using QuickBite.Application.Restaurants;

namespace QuickBite.Api.Controllers;

[ApiController]
[Route("api/restaurants")]
public sealed class RestaurantsController(IRestaurantQueries queries) : ControllerBase
{
    /// <summary>US-01: add a restaurant. It starts closed.</summary>
    [HttpPost]
    [ProducesResponseType<RestaurantResponse>(StatusCodes.Status201Created)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<RestaurantResponse>> Onboard(
        CreateRestaurantRequest request, [FromServices] OnboardRestaurantHandler handler, CancellationToken ct)
    {
        var restaurant = await handler.HandleAsync(request, ct);
        return CreatedAtAction(nameof(Get), new { id = restaurant.Id }, restaurant);
    }

    /// <summary>US-02: browse restaurants, a page at a time.</summary>
    [HttpGet]
    [ProducesResponseType<PagedResult<RestaurantResponse>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    public Task<PagedResult<RestaurantResponse>> Browse([FromQuery] BrowseRestaurantsQuery query, CancellationToken ct) =>
        queries.BrowseAsync(query, ct);

    /// <summary>US-03: view a restaurant and how many dishes it can serve now.</summary>
    [HttpGet("{id:int}")]
    [ProducesResponseType<RestaurantDetailsResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public Task<RestaurantDetailsResponse> Get(int id, CancellationToken ct) => queries.GetAsync(id, ct);

    /// <summary>US-04: open or close. A closed restaurant is still listed but takes no new orders.</summary>
    [HttpPatch("{id:int}/availability")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> SetAvailability(
        int id, SetRestaurantAvailabilityRequest request, [FromServices] SetRestaurantAvailabilityHandler handler, CancellationToken ct)
    {
        await handler.HandleAsync(id, request, ct);
        return NoContent();
    }

    /// <summary>Extra, no story: the orders a restaurant has received, newest first. The web app's kitchen needs it.</summary>
    [HttpGet("{id:int}/orders")]
    [ProducesResponseType<PagedResult<OrderSummaryResponse>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public Task<PagedResult<OrderSummaryResponse>> GetOrders(
        int id, [FromQuery] BrowseOrdersQuery query, [FromServices] IOrderQueries orders, CancellationToken ct) =>
        orders.BrowseByRestaurantAsync(id, query, ct);
}
