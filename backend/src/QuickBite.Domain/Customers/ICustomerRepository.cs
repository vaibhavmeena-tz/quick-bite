namespace QuickBite.Domain.Customers;

public interface ICustomerRepository
{
    Task<Customer?> FindAsync(int id, CancellationToken ct);
    Task<bool> EmailExistsAsync(string normalizedEmail, CancellationToken ct);
    void Add(Customer customer);
}
