using Microsoft.EntityFrameworkCore;
using QuickBite.Application.Customers;
using QuickBite.Domain.Common;

namespace QuickBite.Infrastructure.Persistence.Queries;

internal sealed class CustomerQueries(QuickBiteDbContext db) : ICustomerQueries
{
    public async Task<CustomerResponse> GetAsync(int id, CancellationToken ct) =>
        await db.Customers
            .Where(c => c.Id == id)
            .Select(c => new CustomerResponse(c.Id, c.FullName, c.Email, c.Phone, c.JoinedAt))
            .FirstOrDefaultAsync(ct)
        ?? throw new NotFoundException("Customer", id);
}
