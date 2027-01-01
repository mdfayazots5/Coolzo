using Coolzo.Domain.Enums;
using FluentValidation;

namespace Coolzo.Application.Features.Billing.Adjustments;

public sealed class EditInvoiceCommandValidator : AbstractValidator<EditInvoiceCommand>
{
    public EditInvoiceCommandValidator()
    {
        RuleFor(request => request.InvoiceId).GreaterThan(0);
        RuleFor(request => request.Reason).NotEmpty().WithMessage("Enter a reason.").MaximumLength(256);
        RuleFor(request => request.Lines).NotEmpty();
        RuleForEach(request => request.Lines).ChildRules(line =>
        {
            line.RuleFor(item => item.LineType).Must(type => Enum.TryParse<QuotationLineType>(type, true, out var parsed) && Enum.IsDefined(parsed));
            line.RuleFor(item => item.LineDescription).NotEmpty().MaximumLength(256);
            line.RuleFor(item => item.Quantity).GreaterThan(0).LessThanOrEqualTo(10000);
            line.RuleFor(item => item.UnitPrice).GreaterThanOrEqualTo(0).LessThanOrEqualTo(10000000);
        });
    }
}
