using QuickBite.Domain.Customers;

namespace QuickBite.UnitTests.Customers;

public class CustomerTests
{
    private static readonly DateTimeOffset Now = new(2026, 1, 15, 12, 0, 0, TimeSpan.Zero);

    [Fact]
    public void SignUp_StoresTheEmailInLowerCase()
    {
        var customer = Customer.SignUp("Asha Rao", "Asha.Rao@Example.COM", "9876543210", Now);

        Assert.Equal("asha.rao@example.com", customer.Email);
        Assert.Equal(Now, customer.JoinedAt);
    }

    [Theory]
    [InlineData("not-an-email", "9876543210")]
    [InlineData("a@b.com", "98765")]
    [InlineData("a@b.com", "98765432101")]
    [InlineData("a@b.com", "98765-4321")]
    public void SignUp_BadEmailOrPhone_IsRefused(string email, string phone)
    {
        Assert.Throws<ArgumentException>(() => Customer.SignUp("Asha Rao", email, phone, Now));
    }
}
