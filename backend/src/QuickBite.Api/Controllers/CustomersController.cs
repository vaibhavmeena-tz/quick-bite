using Microsoft.AspNetCore.Mvc;
using QuickBite.Application.Common;
using QuickBite.Application.Customers;
using QuickBite.Application.Orders;

namespace QuickBite.Api.Controllers;

[ApiController]
[Route("api/customers")]
public sealed class CustomersController : ControllerBase
{
    /// <summary>US-09: sign up. An email can be used once, in any letter case.</summary>
    [HttpPost]
    [ProducesResponseType<CustomerResponse>(StatusCodes.Status201Created)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<CustomerResponse>> SignUp(
        SignUpRequest request, [FromServices] SignUpCustomerHandler handler, CancellationToken ct)
    {
        var customer = await handler.HandleAsync(request, ct);
        return CreatedAtAction(nameof(Get), new { id = customer.Id }, customer);
    }

    /// <summary>Extra, no story: where the Location header of a sign-up points.</summary>
    [HttpGet("{id:int}")]
    [ProducesResponseType<CustomerResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public Task<CustomerResponse> Get(int id, [FromServices] ICustomerQueries queries, CancellationToken ct) =>
        queries.GetAsync(id, ct);

    /// <summary>US-12: a customer's orders, newest first.</summary>
    [HttpGet("{id:int}/orders")]
    [ProducesResponseType<PagedResult<OrderSummaryResponse>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public Task<PagedResult<OrderSummaryResponse>> GetOrders(
        int id, [FromQuery] BrowseOrdersQuery query, [FromServices] IOrderQueries orders, CancellationToken ct) =>
        orders.BrowseByCustomerAsync(id, query, ct);
}
