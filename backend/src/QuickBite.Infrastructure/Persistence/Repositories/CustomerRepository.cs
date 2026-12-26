using Microsoft.EntityFrameworkCore;
using QuickBite.Domain.Customers;

namespace QuickBite.Infrastructure.Persistence.Repositories;

internal sealed class CustomerRepository(QuickBiteDbContext db) : ICustomerRepository
{
    public Task<Customer?> FindAsync(int id, CancellationToken ct) =>
        db.Customers.FirstOrDefaultAsync(c => c.Id == id, ct);

    public Task<bool> EmailExistsAsync(string normalizedEmail, CancellationToken ct) =>
        db.Customers.AnyAsync(c => c.Email == normalizedEmail, ct);

    public void Add(Customer customer) => db.Customers.Add(customer);
}
