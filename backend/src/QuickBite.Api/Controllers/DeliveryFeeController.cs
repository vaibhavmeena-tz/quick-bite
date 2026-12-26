using Microsoft.AspNetCore.Mvc;
using QuickBite.Domain.Orders;

namespace QuickBite.Api.Controllers;

[ApiController]
[Route("api/delivery-fee")]
public sealed class DeliveryFeeController(DeliveryFeePolicy deliveryFee) : ControllerBase
{
    /// <summary>Extra, no story: lets the web app show the total before the order is placed. The order itself decides.</summary>
    [HttpGet]
    public DeliveryFeePolicy Get() => deliveryFee;
}
