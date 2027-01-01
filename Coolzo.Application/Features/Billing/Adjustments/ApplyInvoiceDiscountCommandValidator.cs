using FluentValidation;

namespace Coolzo.Application.Features.Billing.Adjustments;

public sealed class ApplyInvoiceDiscountCommandValidator : AbstractValidator<ApplyInvoiceDiscountCommand>
{
    public ApplyInvoiceDiscountCommandValidator()
    {
        RuleFor(request => request.InvoiceId).GreaterThan(0);
        RuleFor(request => request.Amount).GreaterThanOrEqualTo(0);
        RuleFor(request => request.Reason).NotEmpty().WithMessage("Enter a reason.").MaximumLength(256);
    }
}
