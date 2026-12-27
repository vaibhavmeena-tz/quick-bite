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
            ("Paneer Tikka", "Cottage cheese grilled in a clay oven", 220m, DishCategory.Starter, true),
            ("Chicken 65", "Spicy fried chicken with curry leaves", 260m, DishCategory.Starter, false),
            ("Dal Makhani", "Black lentils cooked overnight with butter", 240m, DishCategory.MainCourse, true),
            ("Butter Chicken", "Chicken in a tomato and butter gravy", 340m, DishCategory.MainCourse, false),
            ("Gulab Jamun", "Two pieces, served warm", 90m, DishCategory.Dessert, true),
            ("Sweet Lassi", null, 80m, DishCategory.Beverage, true));

        await AddRestaurantAsync("Dosa Corner", "Bengaluru", open: true, joined: now.AddDays(-60),
            ("Medu Vada", "Two crisp lentil doughnuts", 70m, DishCategory.Starter, true),
            ("Masala Dosa", "With potato filling, sambar and chutney", 110m, DishCategory.MainCourse, true),
            ("Ghee Podi Idli", null, 95m, DishCategory.MainCourse, true),
            ("Filter Coffee", null, 45m, DishCategory.Beverage, true));

        await AddRestaurantAsync("Midnight Biryani", "Pune", open: false, joined: now.AddDays(-30),
            ("Chicken Dum Biryani", "Serves one, with raita", 320m, DishCategory.MainCourse, false),
            ("Veg Dum Biryani", "Serves one, with raita", 260m, DishCategory.MainCourse, true),
            ("Double Ka Meetha", "Hyderabadi bread pudding", 120m, DishCategory.Dessert, true));

        await AddRestaurantAsync("Coastal Catch", "Mumbai", open: true, joined: now.AddDays(-75),
            ("Prawn Koliwada", "Crisp prawns in a chilli and garlic batter", 340m, DishCategory.Starter, false),
            ("Kothimbir Vadi", "Steamed coriander cakes, then fried", 140m, DishCategory.Starter, true),
            ("Surmai Thali", "Kingfish fry, rice, curry and sol kadhi", 480m, DishCategory.MainCourse, false),
            ("Malvani Chicken Curry", "With coconut and roasted spices", 330m, DishCategory.MainCourse, false),
            ("Vegetable Stew", "Coconut milk, served with rice", 230m, DishCategory.MainCourse, true),
            ("Mango Kulfi", "Set in a clay cup", 110m, DishCategory.Dessert, true),
            ("Sol Kadhi", null, 60m, DishCategory.Beverage, true));

        await AddRestaurantAsync("Green Bowl", "Bengaluru", open: true, joined: now.AddDays(-20),
            ("Roasted Makhana", "Fox nuts with ghee and pepper", 120m, DishCategory.Starter, true),
            ("Millet Khichdi", "Foxtail millet, moong dal and vegetables", 210m, DishCategory.MainCourse, true),
            ("Paneer Quinoa Salad", "With lemon and mint", 280m, DishCategory.MainCourse, true),
            ("Grilled Chicken Rice", "Brown rice and greens", 320m, DishCategory.MainCourse, false),
            ("Date and Nut Ladoo", "No added sugar", 100m, DishCategory.Dessert, true),
            ("Tender Coconut Water", null, 70m, DishCategory.Beverage, true));

        await AddRestaurantAsync("Slice Street", "Mumbai", open: true, joined: now.AddDays(-10),
            ("Garlic Bread", "Four pieces, with herb butter", 150m, DishCategory.Starter, true),
            ("Margherita Pizza", "Tomato, mozzarella and basil", 299.50m, DishCategory.MainCourse, true),
            ("Tandoori Chicken Pizza", "With onion and green chilli", 420m, DishCategory.MainCourse, false),
            ("Penne Arrabbiata", "Spicy tomato sauce", 260m, DishCategory.MainCourse, true),
            ("Chocolate Brownie", "Contains egg", 130m, DishCategory.Dessert, false),
            ("Lemon Iced Tea", null, 90m, DishCategory.Beverage, true));

        // One dish is sold out from the start, so the menu shows what that looks like (US-07).
        var soldOut = await db.Dishes.SingleAsync(d => d.Name == "Mango Kulfi");
        soldOut.MakeUnavailable();
        await db.SaveChangesAsync();

        await AddCustomerAsync("Asha Rao", "asha@example.com", "9876543210");
        await AddCustomerAsync("Rohan Mehta", "rohan@example.com", "9812345678");
        await AddCustomerAsync("Fatima Khan", "fatima@example.com", "9900112233");

        async Task AddRestaurantAsync(
            string name, string city, bool open, DateTimeOffset joined,
            params (string Name, string? Description, decimal Price, DishCategory Category, bool Vegetarian)[] menu)
        {
            var restaurant = Restaurant.Onboard(name, city, joined);
            if (open)
                restaurant.Open();
            db.Restaurants.Add(restaurant);
            await db.SaveChangesAsync();

            foreach (var dish in menu)
            {
                db.Dishes.Add(Dish.Create(restaurant.Id, dish.Name, dish.Description, dish.Price, dish.Category, dish.Vegetarian));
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
