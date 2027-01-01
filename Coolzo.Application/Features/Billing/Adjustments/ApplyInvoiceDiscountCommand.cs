using Coolzo.Contracts.Responses.Billing;
using MediatR;

namespace Coolzo.Application.Features.Billing.Adjustments;

// Amount is the total discount on the invoice before GST, not an addition to an earlier one.
public sealed record ApplyInvoiceDiscountCommand(long InvoiceId, decimal Amount, string Reason) : IRequest<InvoiceDetailResponse>;
