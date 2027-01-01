using Coolzo.Api.Filters;
using Coolzo.Contracts.Common;
using Coolzo.Contracts.Responses.Office;
using Coolzo.Domain.Entities;
using Coolzo.Domain.Enums;
using Coolzo.Persistence.Context;
using Coolzo.Shared.Constants;
using Coolzo.Shared.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Coolzo.Api.Controllers;

/// <summary>Read-only lists across customers for the office screens. Each returns the newest records.</summary>
[Route("api")]
public sealed class OfficeViewsController : ApiControllerBase
{
    private const int MaxRows = 500;

    private readonly CoolzoDbContext _dbContext;

    public OfficeViewsController(CoolzoDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    [Authorize(Policy = PermissionNames.CustomerRead)]
    [HttpGet("equipment")]
    public async Task<ActionResult<ApiResponse<IReadOnlyCollection<OfficeEquipmentResponse>>>> ListEquipmentAsync(
        CancellationToken cancellationToken)
    {
        return Success(await LoadEquipmentAsync(null, cancellationToken));
    }

    [Authorize(Policy = PermissionNames.CustomerRead)]
    [HttpGet("equipment/{id:long}")]
    public async Task<ActionResult<ApiResponse<OfficeEquipmentResponse>>> GetEquipmentAsync(long id, CancellationToken cancellationToken)
    {
        var item = (await LoadEquipmentAsync(id, cancellationToken)).FirstOrDefault();

        return item is null ? NotFound() : Success(item);
    }

    [DenyRoles(RoleNames.Helper, RoleNames.Technician)]
    [Authorize(Policy = PermissionNames.ServiceRequestRead)]
    [HttpGet("job-reports")]
    public async Task<ActionResult<ApiResponse<IReadOnlyCollection<OfficeJobReportResponse>>>> ListJobReportsAsync(
        CancellationToken cancellationToken)
    {
        var reports = await JobReportQuery()
            .OrderByDescending(item => item.SubmittedAtUtc)
            .Take(MaxRows)
            .ToListAsync(cancellationToken);
        var response = reports.Select(item => ToJobReport(item, false)).ToArray();

        return Success((IReadOnlyCollection<OfficeJobReportResponse>)response);
    }

    [DenyRoles(RoleNames.Helper, RoleNames.Technician)]
    [Authorize(Policy = PermissionNames.ServiceRequestRead)]
    [HttpGet("job-reports/{id:long}")]
    public async Task<ActionResult<ApiResponse<OfficeJobReportResponse>>> GetJobReportAsync(long id, CancellationToken cancellationToken)
    {
        var report = await JobReportQuery().FirstOrDefaultAsync(item => item.JobReportId == id, cancellationToken);

        return report is null ? NotFound() : Success(ToJobReport(report, true));
    }

    [DenyRoles(RoleNames.Helper, RoleNames.Technician)]
    [Authorize(Policy = PermissionNames.ServiceRequestRead)]
    [HttpGet("job-reports/quality-dashboard")]
    public async Task<ActionResult<ApiResponse<JobQualityResponse>>> GetJobQualityAsync(CancellationToken cancellationToken)
    {
        var reports = await JobReportQuery()
            .OrderByDescending(item => item.SubmittedAtUtc)
            .Take(MaxRows)
            .ToListAsync(cancellationToken);
        var checks = reports.SelectMany(item => item.JobCard?.ChecklistResponses ?? []).Where(item => !item.IsDeleted).ToArray();
        var technicians = reports
            .GroupBy(item => item.Technician?.TechnicianName ?? string.Empty)
            .Select(group => new TechnicianScoreResponse(group.Key, (int)Math.Round(group.Average(item => item.QualityScore))))
            .OrderByDescending(item => item.Score)
            .ToArray();

        return Success(new JobQualityResponse(
            reports.Count,
            Percent(checks.Count(item => item.IsChecked == true), checks.Length),
            reports.Count == 0 ? 0 : Math.Round((decimal)reports.Average(item => item.Photos.Count), 1),
            Percent(reports.Count(item => item.Signatures.Count > 0), reports.Count),
            technicians));
    }

    [Authorize(Policy = PermissionNames.PaymentRead)]
    [HttpGet("payments")]
    public async Task<ActionResult<ApiResponse<IReadOnlyCollection<OfficePaymentResponse>>>> ListPaymentsAsync(
        CancellationToken cancellationToken)
    {
        var payments = await _dbContext.PaymentTransactions
            .AsNoTracking()
            .Include(item => item.InvoiceHeader).ThenInclude(item => item!.Customer)
            .Where(item => !item.IsDeleted)
            .OrderByDescending(item => item.PaymentDateUtc)
            .Take(MaxRows)
            .ToListAsync(cancellationToken);
        var response = payments.Select(ToPayment).ToArray();

        return Success((IReadOnlyCollection<OfficePaymentResponse>)response);
    }

    // GET payments/{id} is taken by the customer app's gateway status, so the record has its own route.
    [Authorize(Policy = PermissionNames.PaymentRead)]
    [HttpGet("payments/{id:long}/detail")]
    public async Task<ActionResult<ApiResponse<OfficePaymentResponse>>> GetPaymentAsync(long id, CancellationToken cancellationToken)
    {
        var payment = await _dbContext.PaymentTransactions
            .AsNoTracking()
            .Include(item => item.InvoiceHeader).ThenInclude(item => item!.Customer)
            .FirstOrDefaultAsync(item => item.PaymentTransactionId == id && !item.IsDeleted, cancellationToken);

        return payment is null ? NotFound() : Success(ToPayment(payment));
    }

    [Authorize(Policy = PermissionNames.PaymentRead)]
    [HttpGet("receipts")]
    public async Task<ActionResult<ApiResponse<IReadOnlyCollection<OfficeReceiptResponse>>>> ListReceiptsAsync(
        CancellationToken cancellationToken)
    {
        var receipts = await _dbContext.PaymentReceipts
            .AsNoTracking()
            .Include(item => item.InvoiceHeader).ThenInclude(item => item!.Customer)
            .Where(item => !item.IsDeleted)
            .OrderByDescending(item => item.ReceiptDateUtc)
            .Take(MaxRows)
            .ToListAsync(cancellationToken);
        var response = receipts.Select(item => new OfficeReceiptResponse(
            item.PaymentReceiptId.ToString(),
            item.PaymentTransactionId.ToString(),
            item.InvoiceHeaderId.ToString(),
            item.InvoiceHeader?.InvoiceNumber ?? string.Empty,
            item.ReceiptNumber,
            item.ReceivedAmount,
            item.ReceiptDateUtc,
            item.InvoiceHeader?.Customer?.CustomerName ?? string.Empty)).ToArray();

        return Success((IReadOnlyCollection<OfficeReceiptResponse>)response);
    }

    // Tax on all invoices, split between parts and everything else by line value. No HSN codes are stored.
    [DenyRoles(RoleNames.MarketingManager, RoleNames.InventoryManager)]
    [Authorize(Policy = PermissionNames.ReportRead)]
    [HttpGet("reports/tax-liability")]
    public async Task<ActionResult<ApiResponse<TaxLiabilityResponse>>> GetTaxLiabilityAsync(CancellationToken cancellationToken)
    {
        var invoices = await _dbContext.InvoiceHeaders
            .AsNoTracking()
            .Include(item => item.Lines)
            .Where(item => !item.IsDeleted)
            .ToListAsync(cancellationToken);
        var total = invoices.Sum(item => item.TaxAmount);
        var parts = invoices.Sum(invoice =>
        {
            var lines = invoice.Lines.Where(line => !line.IsDeleted).ToArray();
            var all = lines.Sum(line => line.LineAmount);

            return all == 0 ? 0 : invoice.TaxAmount * lines.Where(line => line.LineType == QuotationLineType.Part).Sum(line => line.LineAmount) / all;
        });
        parts = Math.Round(parts, 2);

        return Success(new TaxLiabilityResponse(total, total - parts, parts, []));
    }

    [Authorize(Policy = PermissionNames.AmcAssign)]
    [HttpGet("amc/performance-dashboard")]
    public async Task<ActionResult<ApiResponse<AmcPerformanceResponse>>> GetAmcPerformanceAsync(CancellationToken cancellationToken)
    {
        var now = DateTime.UtcNow;
        var contracts = await _dbContext.CustomerAmcs
            .AsNoTracking()
            .Include(item => item.Visits)
            .Where(item => !item.IsDeleted)
            .ToListAsync(cancellationToken);
        var active = contracts.Where(item => item.CurrentStatus == AmcSubscriptionStatus.Active && item.EndDateUtc >= now).ToArray();
        var ended = contracts.Where(item => item.EndDateUtc < now).ToArray();
        var renewed = ended.Count(old => contracts.Any(next => next.CustomerId == old.CustomerId && next.StartDateUtc >= old.EndDateUtc.AddDays(-30) && next.CustomerAmcId != old.CustomerAmcId));
        var dueVisits = contracts.SelectMany(item => item.Visits).Where(item => !item.IsDeleted && item.CurrentStatus != AmcVisitStatus.Cancelled).ToArray();

        return Success(new AmcPerformanceResponse(
            active.Length,
            active.Count(item => item.EndDateUtc <= now.AddDays(30)),
            contracts.Count(item => item.CurrentStatus == AmcSubscriptionStatus.Cancelled),
            contracts.Count(item => item.StartDateUtc >= now.AddDays(-30)),
            Percent(renewed, ended.Length),
            contracts.Where(item => item.CurrentStatus != AmcSubscriptionStatus.Cancelled).Sum(item => item.PriceAmount),
            Percent(dueVisits.Count(item => item.CurrentStatus == AmcVisitStatus.Completed), dueVisits.Length)));
    }

    private static OfficePaymentResponse ToPayment(PaymentTransaction item)
    {
        return new OfficePaymentResponse(
            item.PaymentTransactionId.ToString(),
            item.PaymentTransactionId.ToString(),
            item.InvoiceHeaderId.ToString(),
            item.InvoiceHeader?.InvoiceNumber ?? string.Empty,
            item.InvoiceHeader?.CustomerId.ToString() ?? string.Empty,
            item.InvoiceHeader?.Customer?.CustomerName ?? string.Empty,
            item.PaidAmount,
            item.PaymentMethod == PaymentMethod.Cash ? "cod" : "online",
            "confirmed",
            item.PaymentDateUtc,
            item.GatewayTransactionId,
            item.ReferenceNumber,
            item.TransactionRemarks);
    }

    private static int Percent(int part, int whole) => whole == 0 ? 0 : (int)Math.Round(part * 100m / whole);

    // AMC is sold to the customer, not to one unit, so every unit of a covered customer shows as covered.
    private async Task<IReadOnlyCollection<OfficeEquipmentResponse>> LoadEquipmentAsync(long? id, CancellationToken cancellationToken)
    {
        var units = await _dbContext.CustomerEquipments
            .AsNoTracking()
            .Include(item => item.Customer)
            .Where(item => !item.IsDeleted && (id == null || item.CustomerEquipmentId == id))
            .OrderByDescending(item => item.CustomerEquipmentId)
            .Take(MaxRows)
            .ToListAsync(cancellationToken);
        var customerIds = units.Select(item => item.CustomerId).Distinct().ToArray();
        var now = DateTime.UtcNow;
        var contracts = await _dbContext.CustomerAmcs
            .AsNoTracking()
            .Where(item => !item.IsDeleted && item.CurrentStatus == AmcSubscriptionStatus.Active && item.EndDateUtc >= now && customerIds.Contains(item.CustomerId))
            .ToListAsync(cancellationToken);

        return units.Select(item =>
        {
            var contract = contracts.FirstOrDefault(amc => amc.CustomerId == item.CustomerId);

            return new OfficeEquipmentResponse(
                item.CustomerEquipmentId.ToString(),
                $"EQ-{item.CustomerEquipmentId:D4}",
                item.BrandName,
                item.EquipmentName,
                EquipmentKind(item.EquipmentType),
                item.Capacity,
                item.SerialNumber,
                item.PurchaseDate?.Year ?? 0,
                item.CustomerId.ToString(),
                item.Customer?.CustomerName ?? string.Empty,
                item.LocationLabel,
                string.Empty,
                item.LastServiceDate?.ToString("yyyy-MM-dd"),
                contract is not null,
                contract?.CustomerAmcId.ToString(),
                []);
        }).ToArray();
    }

    private static string EquipmentKind(string value)
    {
        var text = value.ToLowerInvariant();

        return new[] { "window", "cassette", "vrf", "tower" }.FirstOrDefault(text.Contains) ?? "split";
    }

    private IQueryable<JobReport> JobReportQuery()
    {
        return _dbContext.JobReports
            .AsNoTracking()
            .AsSplitQuery()
            .Include(item => item.ServiceRequest).ThenInclude(item => item!.Booking)
            .Include(item => item.Technician)
            .Include(item => item.JobCard).ThenInclude(item => item!.ChecklistResponses).ThenInclude(item => item.ServiceChecklistMaster)
            .Include(item => item.JobCard).ThenInclude(item => item!.PartConsumptions).ThenInclude(item => item.Item)
            .Include(item => item.Photos)
            .Include(item => item.Signatures)
            .Include(item => item.Reviews)
            .Where(item => !item.IsDeleted);
    }

    // The list leaves out the signature image; only the report itself carries it.
    private static OfficeJobReportResponse ToJobReport(JobReport report, bool withSignature)
    {
        var reviews = report.Reviews
            .Where(item => !item.IsDeleted)
            .OrderByDescending(item => item.JobReportReviewId)
            .ToArray();
        var latest = reviews.FirstOrDefault();

        return new OfficeJobReportResponse(
            report.JobReportId.ToString(),
            report.ServiceRequestId.ToString(),
            report.ServiceRequest?.ServiceRequestNumber ?? string.Empty,
            report.TechnicianId.ToString(),
            report.Technician?.TechnicianName ?? string.Empty,
            report.ServiceRequest?.Booking?.ServiceNameSnapshot ?? string.Empty,
            report.SubmittedAtUtc,
            (report.JobCard?.ChecklistResponses ?? [])
                .Where(item => !item.IsDeleted)
                .Select(item => new OfficeChecklistItemResponse(
                    item.ServiceChecklistMaster?.ChecklistTitle ?? string.Empty,
                    item.IsChecked == true ? "completed" : "skipped",
                    item.ResponseRemarks))
                .ToArray(),
            report.Observations,
            (report.JobCard?.PartConsumptions ?? [])
                .Where(item => !item.IsDeleted)
                .Select(item => new OfficePartUsedResponse(item.Item?.ItemName ?? string.Empty, item.QuantityUsed, item.LineAmount))
                .ToArray(),
            report.Photos
                .Where(item => !item.IsDeleted)
                .Select(item => new OfficePhotoResponse(item.StorageUrl, item.PhotoType.ToString().ToLowerInvariant(), item.PhotoRemarks))
                .ToArray(),
            withSignature ? report.Signatures.OrderByDescending(item => item.SignedAtUtc).FirstOrDefault()?.SignatureDataUrl ?? string.Empty : string.Empty,
            report.QualityScore,
            report.IsQualityReviewed,
            latest is null
                ? report.IsQualityReviewed ? "approved" : "pending_review"
                : latest.ReviewStatus.ToString().ToLowerInvariant(),
            latest?.CreatedBy,
            latest?.Reason,
            reviews
                .Select(item => new OfficeReportReviewResponse(item.ReviewStatus.ToString().ToLowerInvariant(), item.Reason, item.CreatedBy, item.ReviewedOnUtc))
                .ToArray());
    }
}
