using Coolzo.Contracts.Requests.Billing;
using Coolzo.Contracts.Responses.Billing;
using MediatR;

namespace Coolzo.Application.Features.Billing.Commands.CreateManualInvoice;

public sealed record CreateManualInvoiceCommand(
    long ServiceRequestId,
    long CustomerId,
    IReadOnlyCollection<QuotationLineRequest> Lines,
    decimal DiscountAmount,
    decimal TaxPercentage,
    string? Remarks) : IRequest<InvoiceDetailResponse>;
