namespace QuickBite.Domain.Orders;

public interface IOrderRepository
{
    Task<Order?> FindAsync(int id, CancellationToken ct);
    void Add(Order order);
}
