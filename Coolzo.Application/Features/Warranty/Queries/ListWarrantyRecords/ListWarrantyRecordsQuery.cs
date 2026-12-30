using Coolzo.Application.Common.Interfaces;
using Coolzo.Contracts.Responses.Warranty;
using Coolzo.Shared.Models;
using MediatR;

namespace Coolzo.Application.Features.Warranty.Queries.ListWarrantyRecords;

public sealed record ListWarrantyRecordsQuery : IRequest<IReadOnlyCollection<WarrantyRecordResponse>>;

// The warranty cover of the newest invoices whose billed service has a warranty rule.
public sealed class ListWarrantyRecordsQueryHandler
    : IRequestHandler<ListWarrantyRecordsQuery, IReadOnlyCollection<WarrantyRecordResponse>>
{
    private const int MaxInvoices = 100;

    private readonly IAmcRepository _amcRepository;
    private readonly ICurrentDateTime _currentDateTime;

    public ListWarrantyRecordsQueryHandler(IAmcRepository amcRepository, ICurrentDateTime currentDateTime)
    {
        _amcRepository = amcRepository;
        _currentDateTime = currentDateTime;
    }

    public async Task<IReadOnlyCollection<WarrantyRecordResponse>> Handle(
        ListWarrantyRecordsQuery request,
        CancellationToken cancellationToken)
    {
        var records = new List<WarrantyRecordResponse>();

        // One invoice at a time: a database context cannot run two queries at once.
        foreach (var invoiceId in await _amcRepository.ListRecentInvoiceIdsAsync(MaxInvoices, cancellationToken))
        {
            var invoice = await _amcRepository.GetInvoiceByIdAsync(invoiceId, cancellationToken);
            var line = invoice is null ? null : WarrantyEligibilityHelper.GetPrimaryBookingLine(invoice);

            if (invoice is null || line is null)
            {
                continue;
            }

            var rule = await _amcRepository.GetMatchingWarrantyRuleAsync(line.ServiceId, line.AcTypeId, line.BrandId, cancellationToken);

            if (rule is null)
            {
                continue;
            }

            var (start, end, _) = WarrantyEligibilityHelper.EvaluateCoverage(invoice, rule, _currentDateTime.UtcNow);

            records.Add(new WarrantyRecordResponse(
                invoice.InvoiceHeaderId,
                invoice.InvoiceNumber,
                WarrantyEligibilityHelper.ResolveServiceName(invoice),
                invoice.Customer?.CustomerName ?? string.Empty,
                start,
                end));
        }

        return records;
    }
}
