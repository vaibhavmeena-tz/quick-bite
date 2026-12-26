using Microsoft.EntityFrameworkCore;
using QuickBite.Domain.Orders;

namespace QuickBite.Infrastructure.Persistence.Repositories;

internal sealed class OrderRepository(QuickBiteDbContext db) : IOrderRepository
{
    /// <summary>Without the lines: this is only used to change the status, which needs none of them.</summary>
    public Task<Order?> FindAsync(int id, CancellationToken ct) =>
        db.Orders.FirstOrDefaultAsync(o => o.Id == id, ct);

    public void Add(Order order) => db.Orders.Add(order);
}
