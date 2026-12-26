using QuickBite.Application.Common;

namespace QuickBite.Application.Orders;

public interface IOrderQueries
{
    /// <exception cref="Domain.Common.NotFoundException">The order does not exist.</exception>
    Task<OrderResponse> GetAsync(int id, CancellationToken ct);

    /// <exception cref="Domain.Common.NotFoundException">The customer does not exist.</exception>
    Task<PagedResult<OrderSummaryResponse>> BrowseByCustomerAsync(int customerId, BrowseOrdersQuery query, CancellationToken ct);

    /// <exception cref="Domain.Common.NotFoundException">The restaurant does not exist.</exception>
    Task<PagedResult<OrderSummaryResponse>> BrowseByRestaurantAsync(int restaurantId, BrowseOrdersQuery query, CancellationToken ct);
}
