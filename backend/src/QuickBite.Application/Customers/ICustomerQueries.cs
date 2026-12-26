namespace QuickBite.Application.Customers;

public interface ICustomerQueries
{
    /// <exception cref="Domain.Common.NotFoundException">The customer does not exist.</exception>
    Task<CustomerResponse> GetAsync(int id, CancellationToken ct);
}
