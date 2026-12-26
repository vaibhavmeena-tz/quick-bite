using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using QuickBite.Domain.Dishes;
using QuickBite.Domain.Restaurants;

namespace QuickBite.Infrastructure.Persistence.Configurations;

internal sealed class DishConfiguration : IEntityTypeConfiguration<Dish>
{
    public void Configure(EntityTypeBuilder<Dish> builder)
    {
        builder.Property(d => d.Name).HasMaxLength(Dish.MaxNameLength);
        builder.Property(d => d.Description).HasMaxLength(Dish.MaxDescriptionLength);
        builder.Property(d => d.Price).HasPrecision(12, 2);

        // Stored as a word, so the table is readable and reordering the enum cannot change old rows.
        builder.Property(d => d.Category).HasConversion<string>().HasMaxLength(20);

        // EF also creates an index on RestaurantId, which every menu query uses.
        builder.HasOne<Restaurant>().WithMany().HasForeignKey(d => d.RestaurantId).OnDelete(DeleteBehavior.Restrict);
    }
}
