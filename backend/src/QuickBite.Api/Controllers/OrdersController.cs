using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ModelBinding;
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

    /// <summary>US-13: move an order one step: Preparing, OutForDelivery, Delivered.</summary>
    [HttpPatch("{id:int}/status")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> ChangeStatus(
        int id, ChangeOrderStatusRequest request, [FromServices] ChangeOrderStatusHandler handler, CancellationToken ct)
    {
        await handler.HandleAsync(id, request, ct);
        return NoContent();
    }

    /// <summary>US-14, US-16: cancel an order the restaurant has not started preparing, saying why.</summary>
    [HttpPost("{id:int}/cancel")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Cancel(
        int id,
        // Allow + Required: no body at all is a missing reason (400), not an unsupported format (415).
        [FromBody(EmptyBodyBehavior = EmptyBodyBehavior.Allow), Required(ErrorMessage = "Send a reason for cancelling.")] CancelOrderRequest request,
        [FromServices] CancelOrderHandler handler, CancellationToken ct)
    {
        await handler.HandleAsync(id, request, ct);
        return NoContent();
    }
}
