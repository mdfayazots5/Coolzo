using Coolzo.Application.Common.Validation;
using FluentValidation;

namespace Coolzo.Application.Features.User.Commands.UpdateUser;

public sealed class UpdateUserCommandValidator : AbstractValidator<UpdateUserCommand>
{
    public UpdateUserCommandValidator()
    {
        RuleFor(request => request.UserId)
            .GreaterThan(0);

        RuleFor(request => request.Email)
            .NotEmpty()
            .Matches(InputRules.EmailPattern).WithMessage("Enter a complete email address.")
            .MaximumLength(128);

        RuleFor(request => request.FullName)
            .NotEmpty()
            .MaximumLength(128);

        RuleFor(request => request.RoleIds)
            .NotEmpty();

        RuleFor(request => request.BranchId)
            .GreaterThan(0)
            .When(request => request.BranchId.HasValue);
    }
}
