using Microsoft.AspNetCore.Mvc;
using QuickBite.Application.Orders;

namespace QuickBite.Api.Controllers;

[ApiController]
[Route("api/orders")]
public sealed class OrdersController(IOrderQueries queries) : ControllerBase
{
    /// <summary>US-10: place an order. We look up the prices and work out the total.</summary>
    [HttpPost]
    [ProducesResponseType<OrderResponse>(StatusCodes.Status201Created)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status422UnprocessableEntity)]
    public async Task<ActionResult<OrderResponse>> Place(
        PlaceOrderRequest request, [FromServices] PlaceOrderHandler handler, CancellationToken ct)
    {
        var orderId = await handler.HandleAsync(request, ct);
        return CreatedAtAction(nameof(Get), new { id = orderId }, await queries.GetAsync(orderId, ct));
    }

    /// <summary>US-11: view an order, with the names and prices from when it was placed.</summary>
    [HttpGet("{id:int}")]
    [ProducesResponseType<OrderResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public Task<OrderResponse> Get(int id, CancellationToken ct) => queries.GetAsync(id, ct);
}
