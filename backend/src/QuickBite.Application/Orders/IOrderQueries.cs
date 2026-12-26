namespace QuickBite.Application.Orders;

public interface IOrderQueries
{
    /// <exception cref="Domain.Common.NotFoundException">The order does not exist.</exception>
    Task<OrderResponse> GetAsync(int id, CancellationToken ct);
}
