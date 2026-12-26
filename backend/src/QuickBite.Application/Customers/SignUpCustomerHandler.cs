using QuickBite.Application.Common;
using QuickBite.Domain.Common;
using QuickBite.Domain.Customers;

namespace QuickBite.Application.Customers;

/// <summary>US-09.</summary>
public sealed class SignUpCustomerHandler(ICustomerRepository customers, IUnitOfWork unitOfWork, TimeProvider clock)
{
    public async Task<CustomerResponse> HandleAsync(SignUpRequest request, CancellationToken ct)
    {
        // This check gives the usual case a clean answer. It cannot stop two sign-ups at the same
        // moment, because both would look before either has saved. The unique index stops those.
        if (await customers.EmailExistsAsync(Customer.NormalizeEmail(request.Email), ct))
            throw new ConflictException(CustomerErrors.EmailTaken);

        var customer = Customer.SignUp(request.FullName, request.Email, request.Phone, clock.GetUtcNow());

        customers.Add(customer);
        await unitOfWork.SaveChangesAsync(ct);

        return CustomerResponse.From(customer);
    }
}

public static class CustomerErrors
{
    public const string EmailTaken = "This email is already registered.";
}
