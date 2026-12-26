using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using QuickBite.Domain.Customers;
using QuickBite.Domain.Dishes;
using QuickBite.Domain.Orders;
using QuickBite.Domain.Restaurants;

namespace QuickBite.Infrastructure.Persistence.Configurations;

internal sealed class OrderConfiguration : IEntityTypeConfiguration<Order>
{
    public void Configure(EntityTypeBuilder<Order> builder)
    {
        builder.Property(o => o.Status).HasConversion<string>().HasMaxLength(20);
        builder.Property(o => o.CancellationReason).HasMaxLength(Order.MaxCancellationReasonLength);
        builder.Property(o => o.Subtotal).HasPrecision(12, 2);
        builder.Property(o => o.DeliveryFee).HasPrecision(12, 2);
        builder.Property(o => o.Total).HasPrecision(12, 2);

        // PostgreSQL gives every row a hidden version (xmin) that changes on each update. EF adds it
        // to the WHERE of an update, so a change based on an old copy of the order is refused.
        builder.Property<uint>("Version").IsRowVersion();

        // Restrict: the database itself refuses to delete a customer or restaurant that has orders.
        builder.HasOne<Customer>().WithMany().HasForeignKey(o => o.CustomerId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<Restaurant>().WithMany().HasForeignKey(o => o.RestaurantId).OnDelete(DeleteBehavior.Restrict);

        // Order history is "this customer, newest first", so the index is in that order.
        builder.HasIndex(o => new { o.CustomerId, o.PlacedAt }).IsDescending(false, true);

        builder.HasMany(o => o.Lines).WithOne().HasForeignKey("OrderId").IsRequired();
    }
}

internal sealed class OrderLineConfiguration : IEntityTypeConfiguration<OrderLine>
{
    public void Configure(EntityTypeBuilder<OrderLine> builder)
    {
        builder.ToTable("OrderLines");
        builder.Property(l => l.DishName).HasMaxLength(Dish.MaxNameLength);
        builder.Property(l => l.UnitPrice).HasPrecision(12, 2);
        builder.Property(l => l.LineTotal).HasPrecision(12, 2);

        builder.HasOne<Dish>().WithMany().HasForeignKey(l => l.DishId).OnDelete(DeleteBehavior.Restrict);
    }
}
