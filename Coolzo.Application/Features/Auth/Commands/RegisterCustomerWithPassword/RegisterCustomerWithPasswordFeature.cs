using Coolzo.Application.Common.Interfaces;
using Coolzo.Application.Common.Security;
using Coolzo.Contracts.Responses.CustomerAuth;
using Coolzo.Domain.Enums;
using Coolzo.Shared.Constants;
using Coolzo.Shared.Exceptions;
using FluentValidation;
using MediatR;

namespace Coolzo.Application.Features.Auth.Commands.RegisterCustomerWithPassword;

public sealed record RegisterCustomerWithPasswordCommand(
    string CustomerName,
    string MobileNumber,
    string? EmailAddress,
    string Password) : IRequest<CustomerAccountResponse>;

public sealed class RegisterCustomerWithPasswordCommandValidator : AbstractValidator<RegisterCustomerWithPasswordCommand>
{
    public RegisterCustomerWithPasswordCommandValidator()
    {
        RuleFor(request => request.CustomerName).NotEmpty().WithMessage("Enter your name.").MaximumLength(128);
        // ten digits, the form bookings store, so an earlier booking under this number is always found
        RuleFor(request => request.MobileNumber)
            .NotEmpty()
            .Matches("^[2-9][0-9]{9}$").WithMessage("Enter your 10-digit mobile number.");
        RuleFor(request => request.EmailAddress)
            .EmailAddress().WithMessage("Enter a complete email address.")
            .MaximumLength(128)
            .When(request => !string.IsNullOrWhiteSpace(request.EmailAddress));
        RuleFor(request => request.Password).NotEmpty().WithMessage("Choose a password.").MaximumLength(128);
    }
}

/// <summary>
/// Sign-up with a password, without a one-time code. Nothing proves who owns the number, so a number
/// that already has a customer record (an account or an earlier booking) is left to the office.
/// </summary>
public sealed class RegisterCustomerWithPasswordCommandHandler
    : IRequestHandler<RegisterCustomerWithPasswordCommand, CustomerAccountResponse>
{
    private readonly IBookingRepository _bookingRepository;
    private readonly CustomerAccountProvisioningService _customerAccountProvisioningService;
    private readonly ICustomerPasswordPolicyService _customerPasswordPolicyService;
    private readonly IUnitOfWork _unitOfWork;

    public RegisterCustomerWithPasswordCommandHandler(
        IBookingRepository bookingRepository,
        CustomerAccountProvisioningService customerAccountProvisioningService,
        ICustomerPasswordPolicyService customerPasswordPolicyService,
        IUnitOfWork unitOfWork)
    {
        _bookingRepository = bookingRepository;
        _customerAccountProvisioningService = customerAccountProvisioningService;
        _customerPasswordPolicyService = customerPasswordPolicyService;
        _unitOfWork = unitOfWork;
    }

    public async Task<CustomerAccountResponse> Handle(RegisterCustomerWithPasswordCommand request, CancellationToken cancellationToken)
    {
        if (await _bookingRepository.GetCustomerByMobileAsync(request.MobileNumber.Trim(), cancellationToken) is not null)
        {
            throw new AppException(
                ErrorCodes.DuplicateValue,
                "We already have records for this mobile number. Sign in, or call us and we will set your password.",
                409);
        }

        var policy = await _customerPasswordPolicyService.ResolvePolicyAsync(cancellationToken);

        if (!policy.AllowSelfRegistrationPassword)
        {
            throw new AppException(ErrorCodes.FeatureDisabled, "Online sign-up is not available. Please call us.", 409);
        }

        if (string.Equals(request.Password, policy.FixedDefaultPassword, StringComparison.Ordinal))
        {
            throw new AppException(ErrorCodes.ValidationFailure, "This password is too common. Choose another.", 400);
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

        // the customer chose this password, so there is nothing temporary to change
        result.User.MustChangePassword = false;
        result.User.IsTemporaryPassword = false;
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return new CustomerAccountResponse(
            result.Customer.CustomerId,
            result.User.UserId,
            result.Customer.CustomerName,
            result.Customer.MobileNumber,
            result.Customer.EmailAddress,
            false,
            false,
            false,
            false,
            result.PreparedPassword.PasswordExpiryOnUtc);
    }
}
