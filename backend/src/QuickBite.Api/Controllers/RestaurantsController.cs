using Microsoft.AspNetCore.Mvc;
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

    /// <summary>US-03: view a restaurant and how many dishes it can serve now.</summary>
    [HttpGet("{id:int}")]
    [ProducesResponseType<RestaurantDetailsResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public Task<RestaurantDetailsResponse> Get(int id, CancellationToken ct) => queries.GetAsync(id, ct);
}
