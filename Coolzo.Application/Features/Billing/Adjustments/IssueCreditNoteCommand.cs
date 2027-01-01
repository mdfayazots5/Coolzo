using Coolzo.Contracts.Responses.Billing;
using MediatR;

namespace Coolzo.Application.Features.Billing.Adjustments;

// Amount is before GST; GST is added at the invoice's rate.
public sealed record IssueCreditNoteCommand(long InvoiceId, decimal Amount, string Reason) : IRequest<InvoiceDetailResponse>;
