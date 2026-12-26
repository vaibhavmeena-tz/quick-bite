using Microsoft.AspNetCore.Mvc;
using QuickBite.Application.Common;
using QuickBite.Application.Dishes;

namespace QuickBite.Api.Controllers;

/// <summary>A dish only exists inside a restaurant's menu, so its URL says which restaurant.</summary>
[ApiController]
[Route("api/restaurants/{restaurantId:int}/dishes")]
public sealed class DishesController : ControllerBase
{
    /// <summary>US-08: browse a restaurant's menu.</summary>
    [HttpGet]
    [ProducesResponseType<PagedResult<DishResponse>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public Task<PagedResult<DishResponse>> BrowseMenu(
        int restaurantId, [FromQuery] BrowseMenuQuery query, [FromServices] IDishQueries queries, CancellationToken ct) =>
        queries.BrowseMenuAsync(restaurantId, query, ct);

    /// <summary>US-05: add a dish. It is available straight away.</summary>
    [HttpPost]
    [ProducesResponseType<DishResponse>(StatusCodes.Status201Created)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<DishResponse>> Add(
        int restaurantId, SaveDishRequest request, [FromServices] AddDishHandler handler, CancellationToken ct)
    {
        var dish = await handler.HandleAsync(restaurantId, request, ct);
        return StatusCode(StatusCodes.Status201Created, dish); // no Location: there is no page for a single dish
    }

    /// <summary>US-06: edit a dish. Orders already placed do not change.</summary>
    [HttpPut("{dishId:int}")]
    [ProducesResponseType<DishResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public Task<DishResponse> Edit(
        int restaurantId, int dishId, SaveDishRequest request, [FromServices] EditDishHandler handler, CancellationToken ct) =>
        handler.HandleAsync(restaurantId, dishId, request, ct);

    /// <summary>US-07: switch a dish on or off. Dishes are never deleted.</summary>
    [HttpPatch("{dishId:int}/availability")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> SetAvailability(
        int restaurantId, int dishId, SetDishAvailabilityRequest request,
        [FromServices] SetDishAvailabilityHandler handler, CancellationToken ct)
    {
        await handler.HandleAsync(restaurantId, dishId, request, ct);
        return NoContent();
    }
}
