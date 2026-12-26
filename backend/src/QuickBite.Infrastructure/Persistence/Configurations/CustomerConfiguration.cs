using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using QuickBite.Domain.Customers;

namespace QuickBite.Infrastructure.Persistence.Configurations;

internal sealed class CustomerConfiguration : IEntityTypeConfiguration<Customer>
{
    public const string UniqueEmailIndex = "IX_Customers_Email";

    public void Configure(EntityTypeBuilder<Customer> builder)
    {
        builder.Property(c => c.FullName).HasMaxLength(Customer.MaxFullNameLength);
        builder.Property(c => c.Email).HasMaxLength(Customer.MaxEmailLength);
        builder.Property(c => c.Phone).HasMaxLength(Customer.PhoneLength);

        builder.HasIndex(c => c.Email).IsUnique().HasDatabaseName(UniqueEmailIndex);
    }
}
