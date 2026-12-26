using Microsoft.AspNetCore.Mvc;
using QuickBite.Application.Customers;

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
}
