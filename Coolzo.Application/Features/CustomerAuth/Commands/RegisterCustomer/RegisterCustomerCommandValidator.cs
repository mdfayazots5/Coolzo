using Coolzo.Application.Common.Validation;
using FluentValidation;

namespace Coolzo.Application.Features.CustomerAuth.Commands.RegisterCustomer;

public sealed class RegisterCustomerCommandValidator : AbstractValidator<RegisterCustomerCommand>
{
    public RegisterCustomerCommandValidator()
    {
        RuleFor(request => request.CustomerName)
            .NotEmpty()
            .MaximumLength(128);

        RuleFor(request => request.MobileNumber)
            .NotEmpty()
            .Matches(InputRules.MobilePattern).WithMessage("Enter a mobile number of 10 to 13 digits.");

        RuleFor(request => request.EmailAddress)
            .Matches(InputRules.EmailPattern).WithMessage("Enter a complete email address.")
            .MaximumLength(128)
            .When(request => !string.IsNullOrWhiteSpace(request.EmailAddress));

        RuleFor(request => request.Password)
            .MaximumLength(512)
            .When(request => request.Password is not null);
    }
}
