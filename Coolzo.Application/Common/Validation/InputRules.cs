using FluentValidation;

namespace Coolzo.Application.Common.Validation;

/// <summary>Field rules shared by the validators that accept the same kind of value.</summary>
public static class InputRules
{
    public const string EmailPattern = @"^[^@\s]+@[^@\s]+\.[^@\s]+$";

    public const string UserNamePattern = @"^[A-Za-z0-9._@+-]+$";

    public const string MobilePattern = @"^\+?[0-9]{10,13}$";

    public static IRuleBuilderOptions<T, string> StrongPassword<T>(this IRuleBuilder<T, string> rule)
    {
        return rule
            .NotEmpty()
            .MinimumLength(8)
            .MaximumLength(128)
            .Matches("[A-Za-z]").WithMessage("The password must contain at least one letter.")
            .Matches("[0-9]").WithMessage("The password must contain at least one number.");
    }
}
