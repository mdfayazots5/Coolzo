using Coolzo.Application.Common.Interfaces;
using Coolzo.Contracts.Responses.Billing;
using Coolzo.Shared.Constants;
using Coolzo.Shared.Exceptions;
using MediatR;

namespace Coolzo.Application.Features.Billing.Adjustments;

public sealed class GetInvoiceVersionsQueryHandler : IRequestHandler<GetInvoiceVersionsQuery, IReadOnlyCollection<InvoiceVersionResponse>>
{
    private readonly IInvoiceAdjustmentRepository _adjustmentRepository;
    private readonly BillingAccessService _billingAccessService;
    private readonly IBillingRepository _billingRepository;

    public GetInvoiceVersionsQueryHandler(
        IBillingRepository billingRepository,
        IInvoiceAdjustmentRepository adjustmentRepository,
        BillingAccessService billingAccessService)
    {
        _billingRepository = billingRepository;
        _adjustmentRepository = adjustmentRepository;
        _billingAccessService = billingAccessService;
    }

    public async Task<IReadOnlyCollection<InvoiceVersionResponse>> Handle(GetInvoiceVersionsQuery request, CancellationToken cancellationToken)
    {
        // Office history: customers do not get it.
        if (!_billingAccessService.HasInvoiceReadAccess())
        {
            throw new AppException(ErrorCodes.Forbidden, "The current user cannot see invoice versions.", 403);
        }

        var invoice = await _billingRepository.GetInvoiceByIdAsync(request.InvoiceId, cancellationToken)
            ?? throw new AppException(ErrorCodes.NotFound, "The requested invoice could not be found.", 404);
        var versions = await _adjustmentRepository.GetVersionsAsync(invoice.InvoiceHeaderId, cancellationToken);

        return versions
            .Select(version => new InvoiceVersionResponse(
                version.InvoiceVersionId,
                version.VersionNumber,
                version.ChangeType.ToString(),
                version.Reason,
                version.PreviousGrandTotalAmount,
                version.NewGrandTotalAmount,
                version.CreatedBy,
                version.ChangedOnUtc,
                version.SnapshotJson))
            .ToArray();
    }
}
