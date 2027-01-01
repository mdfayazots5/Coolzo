using Coolzo.Contracts.Requests.Billing;
using Coolzo.Contracts.Responses.Billing;
using MediatR;

namespace Coolzo.Application.Features.Billing.Adjustments;

public sealed record EditInvoiceCommand(
    long InvoiceId,
    IReadOnlyCollection<QuotationLineRequest> Lines,
    string Reason) : IRequest<InvoiceDetailResponse>;
