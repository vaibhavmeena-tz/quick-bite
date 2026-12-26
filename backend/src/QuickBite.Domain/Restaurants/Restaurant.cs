using QuickBite.Domain.Common;

namespace QuickBite.Domain.Restaurants;

public sealed class Restaurant
{
    public const int MaxNameLength = 100;
    public const int MaxCityLength = 100;

    private Restaurant() { } // EF Core

    public int Id { get; private set; }
    public string Name { get; private set; } = "";
    public string City { get; private set; } = "";
    public bool IsOpen { get; private set; }
    public DateTimeOffset JoinedAt { get; private set; }

    /// <summary>The only way to create a restaurant. It always starts closed (US-01).</summary>
    public static Restaurant Onboard(string name, string city, DateTimeOffset now) => new()
    {
        Name = Guard.Text(name, MaxNameLength, nameof(name)),
        City = Guard.Text(city, MaxCityLength, nameof(city)),
        IsOpen = false,
        JoinedAt = now
    };

    public void Open() => IsOpen = true;

    /// <summary>Stops new orders only. Orders already placed carry on (US-04).</summary>
    public void Close() => IsOpen = false;
}
