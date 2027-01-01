using Coolzo.Application.Common.Interfaces;
using Coolzo.Application.Common.Security;
using Coolzo.Contracts.Responses.CustomerAuth;
using Coolzo.Domain.Enums;
using Coolzo.Shared.Constants;
using Coolzo.Shared.Exceptions;
using MediatR;

namespace Coolzo.Application.Features.CustomerAuth.Commands.RegisterCustomer;

public sealed class RegisterCustomerCommandHandler : IRequestHandler<RegisterCustomerCommand, CustomerAccountResponse>
{
    private readonly IBookingRepository _bookingRepository;
    private readonly CustomerAccountProvisioningService _customerAccountProvisioningService;

    public RegisterCustomerCommandHandler(
        IBookingRepository bookingRepository,
        CustomerAccountProvisioningService customerAccountProvisioningService)
    {
        _bookingRepository = bookingRepository;
        _customerAccountProvisioningService = customerAccountProvisioningService;
    }

    public async Task<CustomerAccountResponse> Handle(RegisterCustomerCommand request, CancellationToken cancellationToken)
    {
        // Nothing proves who owns the number, so one with an account or an earlier booking is left to the office.
        if (await _bookingRepository.GetCustomerByMobileAsync(request.MobileNumber.Trim(), cancellationToken) is not null)
        {
            throw new AppException(
                ErrorCodes.DuplicateValue,
                "We already have records for this mobile number. Sign in, or call us and we will set your password.",
                409);
        }

        var result = await _customerAccountProvisioningService.ProvisionAsync(
            new CustomerAccountProvisioningRequest(
                request.CustomerName,
                request.MobileNumber,
                request.EmailAddress,
                request.Password),
            CustomerPasswordChangeSource.SelfRegistration,
            "CustomerSelfRegister",
            cancellationToken);

        return new CustomerAccountResponse(
            result.Customer.CustomerId,
            result.User.UserId,
            result.Customer.CustomerName,
            result.Customer.MobileNumber,
            result.Customer.EmailAddress,
            result.PreparedPassword.PasswordGenerated,
            result.PreparedPassword.RequiresPasswordDelivery,
            result.PreparedPassword.MustChangePassword,
            result.PreparedPassword.IsTemporaryPassword,
            result.PreparedPassword.PasswordExpiryOnUtc);
    }
}
