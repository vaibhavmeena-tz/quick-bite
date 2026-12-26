using System.ComponentModel.DataAnnotations;
using QuickBite.Application.Common;
using QuickBite.Domain.Customers;

namespace QuickBite.Application.Customers;

public sealed record SignUpRequest
{
    [Required, Text(Customer.MaxFullNameLength)]
    public string FullName { get; init; } = "";

    [Required, Text(Customer.MaxEmailLength)]
    [RegularExpression(Customer.EmailPattern, ErrorMessage = "Email must be a valid email address.")]
    public string Email { get; init; } = "";

    [Required, RegularExpression(Customer.PhonePattern, ErrorMessage = "Phone must be exactly 10 digits.")]
    public string Phone { get; init; } = "";
}

public sealed record CustomerResponse(int Id, string FullName, string Email, string Phone, DateTimeOffset JoinedAt)
{
    public static CustomerResponse From(Customer c) => new(c.Id, c.FullName, c.Email, c.Phone, c.JoinedAt);
}
