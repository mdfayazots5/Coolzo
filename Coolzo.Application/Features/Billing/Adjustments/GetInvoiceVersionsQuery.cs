using Coolzo.Contracts.Responses.Billing;
using MediatR;

namespace Coolzo.Application.Features.Billing.Adjustments;

public sealed record GetInvoiceVersionsQuery(long InvoiceId) : IRequest<IReadOnlyCollection<InvoiceVersionResponse>>;
