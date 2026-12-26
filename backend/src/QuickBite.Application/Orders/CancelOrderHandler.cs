using Microsoft.Extensions.Logging;
using QuickBite.Application.Common;
using QuickBite.Domain.Common;
using QuickBite.Domain.Orders;

namespace QuickBite.Application.Orders;

/// <summary>US-14, and US-16 for the reason.</summary>
public sealed class CancelOrderHandler(
    IOrderRepository orders, IUnitOfWork unitOfWork, TimeProvider clock, ILogger<CancelOrderHandler> logger)
{
    public async Task HandleAsync(int id, CancelOrderRequest request, CancellationToken ct)
    {
        var order = await orders.FindAsync(id, ct) ?? throw new NotFoundException("Order", id);
        var from = order.Status;

        order.Cancel(request.Reason, clock.GetUtcNow());
        await unitOfWork.SaveChangesAsync(ct);

        logger.LogInformation("Order {OrderId} moved from {FromStatus} to {ToStatus}", id, from, order.Status);
    }
}
