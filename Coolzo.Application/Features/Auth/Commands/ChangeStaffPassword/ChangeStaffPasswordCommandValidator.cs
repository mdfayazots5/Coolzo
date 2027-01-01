using Coolzo.Application.Common.Validation;
using FluentValidation;

namespace Coolzo.Application.Features.Auth.Commands.ChangeStaffPassword;

public sealed class ChangeStaffPasswordCommandValidator : AbstractValidator<ChangeStaffPasswordCommand>
{
    public ChangeStaffPasswordCommandValidator()
    {
        RuleFor(request => request.CurrentPassword).NotEmpty().MaximumLength(512);
        RuleFor(request => request.NewPassword)
            .StrongPassword()
            .NotEqual(request => request.CurrentPassword)
            .WithMessage("The new password must be different from the current one.");
    }
}
