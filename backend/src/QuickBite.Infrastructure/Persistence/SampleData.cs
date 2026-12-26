using Microsoft.EntityFrameworkCore;
using QuickBite.Domain.Customers;
using QuickBite.Domain.Dishes;
using QuickBite.Domain.Restaurants;

namespace QuickBite.Infrastructure.Persistence;

/// <summary>Something to look at after a fresh clone. Runs in Development only, and only on an empty database.</summary>
public static class SampleData
{
    public static async Task AddIfEmptyAsync(QuickBiteDbContext db)
    {
        if (await db.Restaurants.AnyAsync())
            return;

        var now = DateTimeOffset.UtcNow;

        // Saved one by one, so the IDs are the same on every machine (Spice Route is always 1).
        await AddRestaurantAsync("Spice Route", "Pune", open: true, joined: now.AddDays(-90),
            ("Paneer Tikka", "Cottage cheese grilled in a clay oven", 220m, DishCategory.Starter),
            ("Chicken 65", "Spicy fried chicken with curry leaves", 260m, DishCategory.Starter),
            ("Dal Makhani", "Black lentils cooked overnight with butter", 240m, DishCategory.MainCourse),
            ("Butter Chicken", "Chicken in a tomato and butter gravy", 340m, DishCategory.MainCourse),
            ("Gulab Jamun", "Two pieces, served warm", 90m, DishCategory.Dessert),
            ("Sweet Lassi", null, 80m, DishCategory.Beverage));

        await AddRestaurantAsync("Dosa Corner", "Bengaluru", open: true, joined: now.AddDays(-60),
            ("Medu Vada", "Two crisp lentil doughnuts", 70m, DishCategory.Starter),
            ("Masala Dosa", "With potato filling, sambar and chutney", 110m, DishCategory.MainCourse),
            ("Ghee Podi Idli", null, 95m, DishCategory.MainCourse),
            ("Filter Coffee", null, 45m, DishCategory.Beverage));

        await AddRestaurantAsync("Midnight Biryani", "Pune", open: false, joined: now.AddDays(-30),
            ("Chicken Dum Biryani", "Serves one, with raita", 320m, DishCategory.MainCourse),
            ("Veg Dum Biryani", "Serves one, with raita", 260m, DishCategory.MainCourse),
            ("Double Ka Meetha", "Hyderabadi bread pudding", 120m, DishCategory.Dessert));

        await AddCustomerAsync("Asha Rao", "asha@example.com", "9876543210");
        await AddCustomerAsync("Rohan Mehta", "rohan@example.com", "9812345678");
        await AddCustomerAsync("Fatima Khan", "fatima@example.com", "9900112233");

        async Task AddRestaurantAsync(
            string name, string city, bool open, DateTimeOffset joined,
            params (string Name, string? Description, decimal Price, DishCategory Category)[] menu)
        {
            var restaurant = Restaurant.Onboard(name, city, joined);
            if (open)
                restaurant.Open();
            db.Restaurants.Add(restaurant);
            await db.SaveChangesAsync();

            foreach (var dish in menu)
            {
                db.Dishes.Add(Dish.Create(restaurant.Id, dish.Name, dish.Description, dish.Price, dish.Category));
                await db.SaveChangesAsync();
            }
        }

        async Task AddCustomerAsync(string fullName, string email, string phone)
        {
            db.Customers.Add(Customer.SignUp(fullName, email, phone, now));
            await db.SaveChangesAsync();
        }
    }
}
