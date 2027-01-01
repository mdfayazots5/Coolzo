using FluentValidation;

namespace Coolzo.Application.Features.Billing.Adjustments;

public sealed class IssueCreditNoteCommandValidator : AbstractValidator<IssueCreditNoteCommand>
{
    public IssueCreditNoteCommandValidator()
    {
        RuleFor(request => request.InvoiceId).GreaterThan(0);
        RuleFor(request => request.Amount).GreaterThan(0);
        RuleFor(request => request.Reason).NotEmpty().WithMessage("Enter a reason.").MaximumLength(256);
    }
}
