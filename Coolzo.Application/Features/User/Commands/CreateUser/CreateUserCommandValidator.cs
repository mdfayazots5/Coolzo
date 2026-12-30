using Coolzo.Application.Common.Validation;
using FluentValidation;

namespace Coolzo.Application.Features.User.Commands.CreateUser;

public sealed class CreateUserCommandValidator : AbstractValidator<CreateUserCommand>
{
    public CreateUserCommandValidator()
    {
        RuleFor(request => request.UserName)
            .NotEmpty()
            .MaximumLength(128)
            .Matches(InputRules.UserNamePattern).WithMessage("The user name can use letters, numbers and . _ - @ +, without spaces.");

        RuleFor(request => request.Email)
            .NotEmpty()
            .Matches(InputRules.EmailPattern).WithMessage("Enter a complete email address.")
            .MaximumLength(128);

        RuleFor(request => request.FullName)
            .NotEmpty()
            .MaximumLength(128);

        RuleFor(request => request.Password).StrongPassword();

        RuleFor(request => request.RoleIds)
            .NotEmpty();

        RuleFor(request => request.BranchId)
            .GreaterThan(0)
            .When(request => request.BranchId.HasValue);
    }
}
