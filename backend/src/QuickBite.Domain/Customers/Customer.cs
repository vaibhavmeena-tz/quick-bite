using System.Text.RegularExpressions;
using QuickBite.Domain.Common;

namespace QuickBite.Domain.Customers;

public sealed class Customer
{
    public const int MaxFullNameLength = 100;
    public const int MaxEmailLength = 254;
    public const int PhoneLength = 10;

    // Something, one @, something, a dot, something. Only a real mail can prove more than this.
    public const string EmailPattern = @"^[^@\s]+@[^@\s]+\.[^@\s]+$";
    public const string PhonePattern = "^[0-9]{10}$";

    private Customer() { } // EF Core

    public int Id { get; private set; }
    public string FullName { get; private set; } = "";
    public string Email { get; private set; } = "";
    public string Phone { get; private set; } = "";
    public DateTimeOffset JoinedAt { get; private set; }

    public static Customer SignUp(string fullName, string email, string phone, DateTimeOffset now)
    {
        if (!Regex.IsMatch(email, EmailPattern))
            throw new ArgumentException("Not a valid email address.", nameof(email));
        if (!Regex.IsMatch(phone, PhonePattern))
            throw new ArgumentException($"A phone number has {PhoneLength} digits.", nameof(phone));

        return new Customer
        {
            FullName = Guard.Text(fullName, MaxFullNameLength, nameof(fullName)),
            Email = Guard.Text(NormalizeEmail(email), MaxEmailLength, nameof(email)),
            Phone = phone,
            JoinedAt = now
        };
    }

    /// <summary>Emails are always stored in lower case, so ASHA@x.com and asha@x.com are the same person (US-09).</summary>
    public static string NormalizeEmail(string email) => email.ToLowerInvariant();
}
