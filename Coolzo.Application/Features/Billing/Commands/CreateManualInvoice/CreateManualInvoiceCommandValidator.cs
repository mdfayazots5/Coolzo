using Coolzo.Domain.Enums;
using FluentValidation;

namespace Coolzo.Application.Features.Billing.Commands.CreateManualInvoice;

public sealed class CreateManualInvoiceCommandValidator : AbstractValidator<CreateManualInvoiceCommand>
{
    public CreateManualInvoiceCommandValidator()
    {
        RuleFor(request => request.ServiceRequestId).GreaterThan(0).WithMessage("Choose a service request.");
        RuleFor(request => request.CustomerId).GreaterThan(0);
        RuleFor(request => request.Lines).NotEmpty();
        RuleFor(request => request.DiscountAmount).GreaterThanOrEqualTo(0.00m);
        RuleFor(request => request)
            .Must(request => request.Lines is null || request.DiscountAmount <= request.Lines.Sum(line => line.Quantity * line.UnitPrice))
            .WithMessage("The discount cannot be more than the subtotal.");
        RuleFor(request => request.TaxPercentage).InclusiveBetween(0.00m, 100.00m);
        RuleFor(request => request.Remarks).MaximumLength(512);
        RuleForEach(request => request.Lines).ChildRules(line =>
        {
            line.RuleFor(item => item.LineType)
                .Must(value => Enum.TryParse<QuotationLineType>(value, true, out _))
                .WithMessage("Invoice line type is invalid.");
            line.RuleFor(item => item.LineDescription).NotEmpty().MaximumLength(256);
            line.RuleFor(item => item.Quantity).GreaterThan(0.00m);
            line.RuleFor(item => item.UnitPrice).GreaterThanOrEqualTo(0.00m);
        });
    }
}
