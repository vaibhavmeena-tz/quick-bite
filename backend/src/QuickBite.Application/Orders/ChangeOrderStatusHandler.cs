using Microsoft.Extensions.Logging;
using QuickBite.Application.Common;
using QuickBite.Domain.Common;
using QuickBite.Domain.Orders;

namespace QuickBite.Application.Orders;

/// <summary>US-13. Moves an order one step forward.</summary>
public sealed class ChangeOrderStatusHandler(
    IOrderRepository orders, IUnitOfWork unitOfWork, TimeProvider clock, ILogger<ChangeOrderStatusHandler> logger)
{
    public async Task HandleAsync(int id, ChangeOrderStatusRequest request, CancellationToken ct)
    {
        var order = await orders.FindAsync(id, ct) ?? throw new NotFoundException("Order", id);
        var from = order.Status;

        order.MoveTo(request.Status!.Value, clock.GetUtcNow());
        await unitOfWork.SaveChangesAsync(ct);

        logger.LogInformation("Order {OrderId} moved from {FromStatus} to {ToStatus}", id, from, order.Status);
    }
}
