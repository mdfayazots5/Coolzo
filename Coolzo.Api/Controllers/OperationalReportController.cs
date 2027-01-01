using Coolzo.Application.Features.Analytics.Queries.GetCustomerAnalytics;
using Coolzo.Application.Features.Analytics.Queries.GetTechnicianPerformance;
using Coolzo.Contracts.Common;
using Coolzo.Domain.Enums;
using Coolzo.Persistence.Context;
using Coolzo.Shared.Constants;
using Coolzo.Shared.Exceptions;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Coolzo.Api.Controllers;

/// <summary>The named reports of the office screens, each a table built from stored records.</summary>
[Authorize(Policy = PermissionNames.ReportRead)]
[Route("api/reports")]
public sealed class OperationalReportController : ApiControllerBase
{
    private const int MaxRows = 500;

    // Emergency service levels: assignment in 30 minutes, technician on site in 4 hours.
    private static readonly TimeSpan AssignmentLimit = TimeSpan.FromMinutes(30);
    private static readonly TimeSpan ArrivalLimit = TimeSpan.FromHours(4);

    // Slot dates are Indian calendar dates and reports are read in India.
    private static readonly TimeSpan IndiaOffset = TimeSpan.FromMinutes(330);

    private readonly CoolzoDbContext _dbContext;
    private readonly ISender _sender;

    public OperationalReportController(CoolzoDbContext dbContext, ISender sender)
    {
        _dbContext = dbContext;
        _sender = sender;
    }

    [HttpGet("{reportType:regex(^(daily-job-sheet|technician-performance|sla-compliance|customer-retention|amc-performance|parts-consumption|financial-summary|warranty-revisit)$)}")]
    [ProducesResponseType(typeof(ApiResponse<OperationalReportResponse>), StatusCodes.Status200OK)]
    public async Task<ActionResult<ApiResponse<OperationalReportResponse>>> GetAsync(
        [FromRoute] string reportType,
        [FromQuery] DateOnly? date,
        CancellationToken cancellationToken)
    {
        var type = reportType.ToLowerInvariant();

        if (type == "financial-summary" &&
            (User.IsInRole(RoleNames.MarketingManager) || User.IsInRole(RoleNames.InventoryManager)))
        {
            throw new AppException(ErrorCodes.Forbidden, "You do not have access to money reports.", 403);
        }

        var today = DateOnly.FromDateTime(DateTime.UtcNow + IndiaOffset);
        var (title, rows) = type switch
        {
            "daily-job-sheet" => ("Daily Job Sheet", await DailyJobSheetAsync(date ?? today, cancellationToken)),
            "technician-performance" => ("Technician Performance", await TechnicianPerformanceAsync(cancellationToken)),
            "sla-compliance" => ("SLA Compliance (emergency jobs)", await SlaComplianceAsync(cancellationToken)),
            "customer-retention" => ("Customer Retention", await CustomerRetentionAsync(cancellationToken)),
            "amc-performance" => ("AMC Performance", await AmcPerformanceAsync(cancellationToken)),
            "parts-consumption" => ("Parts Consumption", await PartsConsumptionAsync(cancellationToken)),
            "financial-summary" => ("Financial Summary", await FinancialSummaryAsync(cancellationToken)),
            _ => ("Warranty Revisit", await WarrantyRevisitAsync(cancellationToken)),
        };

        return Success(new OperationalReportResponse(title, DateTime.UtcNow, rows));
    }

    private async Task<object[]> DailyJobSheetAsync(DateOnly day, CancellationToken cancellationToken)
    {
        var dayStartUtc = day.ToDateTime(TimeOnly.MinValue, DateTimeKind.Utc) - IndiaOffset;
        var dayEndUtc = dayStartUtc.AddDays(1);
        var jobs = await _dbContext.ServiceRequests
            .AsNoTracking()
            .Include(item => item.Booking).ThenInclude(booking => booking!.SlotAvailability)
            .Include(item => item.Assignments).ThenInclude(assignment => assignment.Technician)
            .Where(item => !item.IsDeleted &&
                item.CurrentStatus != ServiceRequestStatus.Cancelled &&
                (item.Booking!.SlotAvailability != null
                    ? item.Booking.SlotAvailability.SlotDate == day
                    : item.ServiceRequestDateUtc >= dayStartUtc && item.ServiceRequestDateUtc < dayEndUtc))
            .OrderBy(item => item.ServiceRequestNumber)
            .Take(MaxRows)
            .ToListAsync(cancellationToken);

        return jobs.Select(item => (object)new
        {
            Technician = item.Assignments.FirstOrDefault(assignment => !assignment.IsDeleted && assignment.IsActiveAssignment)?.Technician?.TechnicianName ?? "Not assigned",
            ServiceRequest = item.ServiceRequestNumber,
            Customer = item.Booking?.CustomerNameSnapshot ?? string.Empty,
            Service = item.Booking?.ServiceNameSnapshot ?? string.Empty,
            Zone = item.Booking?.ZoneNameSnapshot ?? string.Empty,
            Status = item.CurrentStatus.ToString(),
        }).ToArray();
    }

    private async Task<object[]> TechnicianPerformanceAsync(CancellationToken cancellationToken)
    {
        var performance = await _sender.Send(new GetTechnicianPerformanceQuery(null, null, null, null, null), cancellationToken);

        return performance.Technicians.Select(item => (object)new
        {
            Technician = item.TechnicianName,
            item.JobsAssigned,
            item.JobsCompleted,
            CompletionPercent = item.CompletionRatePercentage,
            item.AverageCompletionHours,
            OpenJobs = item.CurrentWorkload,
        }).ToArray();
    }

    private async Task<object[]> SlaComplianceAsync(CancellationToken cancellationToken)
    {
        var jobs = await _dbContext.ServiceRequests
            .AsNoTracking()
            .Include(item => item.Booking)
            .Include(item => item.Assignments)
            .Include(item => item.StatusHistories)
            .Where(item => !item.IsDeleted && item.Booking!.IsEmergency && item.CurrentStatus != ServiceRequestStatus.Cancelled)
            .OrderByDescending(item => item.ServiceRequestDateUtc)
            .Take(MaxRows)
            .ToListAsync(cancellationToken);
        var now = DateTime.UtcNow;

        return jobs.Select(item =>
        {
            var raisedUtc = item.Booking!.BookingDateUtc;
            var assignedUtc = item.Assignments.Where(entry => !entry.IsDeleted).Min(entry => (DateTime?)entry.AssignedDateUtc);
            var reachedUtc = item.StatusHistories
                .Where(entry => !entry.IsDeleted && entry.Status == ServiceRequestStatus.Reached)
                .Min(entry => (DateTime?)entry.StatusDateUtc);

            return (object)new
            {
                ServiceRequest = item.ServiceRequestNumber,
                Raised = Show(raisedUtc),
                AssignedIn30Minutes = Judge(raisedUtc, assignedUtc, AssignmentLimit, now),
                OnSiteIn4Hours = Judge(raisedUtc, reachedUtc, ArrivalLimit, now),
            };
        }).ToArray();
    }

    private async Task<object[]> CustomerRetentionAsync(CancellationToken cancellationToken)
    {
        var customers = await _sender.Send(new GetCustomerAnalyticsQuery(null, null, null), cancellationToken);

        return
        [
            new { Measure = "All customers", Value = (decimal)customers.TotalCustomers },
            new { Measure = "New customers", Value = (decimal)customers.NewCustomers },
            new { Measure = "Returning customers", Value = (decimal)customers.ReturningCustomers },
            new { Measure = "Booked more than once", Value = (decimal)customers.RepeatCustomers },
            new { Measure = "Repeat rate (%)", Value = customers.RepeatRatePercentage },
            new { Measure = "On an annual maintenance contract", Value = (decimal)customers.AmcCustomers },
        ];
    }

    private async Task<object[]> AmcPerformanceAsync(CancellationToken cancellationToken)
    {
        var contracts = await _dbContext.CustomerAmcs
            .AsNoTracking()
            .Include(item => item.AmcPlan)
            .Include(item => item.Visits)
            .Where(item => !item.IsDeleted)
            .ToListAsync(cancellationToken);
        var now = DateTime.UtcNow;

        return contracts
            .GroupBy(item => item.AmcPlan?.PlanName ?? "Unknown plan")
            .OrderBy(group => group.Key)
            .Select(group =>
            {
                var visits = group.SelectMany(item => item.Visits).Where(item => !item.IsDeleted).ToArray();

                return (object)new
                {
                    Plan = group.Key,
                    Contracts = group.Count(),
                    Active = group.Count(item => item.CurrentStatus == AmcSubscriptionStatus.Active && item.EndDateUtc >= now),
                    VisitsDone = visits.Count(item => item.CurrentStatus == AmcVisitStatus.Completed),
                    VisitsMissed = visits.Count(item => item.CurrentStatus == AmcVisitStatus.Missed),
                    ContractValue = group.Where(item => item.CurrentStatus != AmcSubscriptionStatus.Cancelled).Sum(item => item.PriceAmount),
                };
            })
            .ToArray();
    }

    private async Task<object[]> PartsConsumptionAsync(CancellationToken cancellationToken)
    {
        var used = await _dbContext.JobPartConsumptions
            .AsNoTracking()
            .Include(item => item.Item)
            .Where(item => !item.IsDeleted)
            .ToListAsync(cancellationToken);

        return used
            .GroupBy(item => item.Item?.ItemName ?? $"Part {item.ItemId}")
            .OrderByDescending(group => group.Sum(item => item.QuantityUsed))
            .Take(MaxRows)
            .Select(group => (object)new
            {
                Part = group.Key,
                QuantityUsed = group.Sum(item => item.QuantityUsed),
                Jobs = group.Select(item => item.JobCardId).Distinct().Count(),
                Amount = group.Sum(item => item.LineAmount),
            })
            .ToArray();
    }

    private async Task<object[]> FinancialSummaryAsync(CancellationToken cancellationToken)
    {
        var invoices = await _dbContext.InvoiceHeaders
            .AsNoTracking()
            .Where(item => !item.IsDeleted)
            .Select(item => new { item.InvoiceDateUtc, item.GrandTotalAmount, item.PaidAmount, item.BalanceAmount })
            .ToListAsync(cancellationToken);

        return invoices
            .GroupBy(item => (item.InvoiceDateUtc + IndiaOffset).ToString("yyyy-MM"))
            .OrderByDescending(group => group.Key)
            .Select(group => (object)new
            {
                Month = group.Key,
                Invoices = group.Count(),
                Billed = group.Sum(item => item.GrandTotalAmount),
                Collected = group.Sum(item => item.PaidAmount),
                StillDue = group.Sum(item => item.BalanceAmount),
            })
            .ToArray();
    }

    private async Task<object[]> WarrantyRevisitAsync(CancellationToken cancellationToken)
    {
        var revisits = await _dbContext.RevisitRequests
            .AsNoTracking()
            .Include(item => item.OriginalServiceRequest)
            .Where(item => !item.IsDeleted)
            .OrderByDescending(item => item.RequestedDateUtc)
            .Take(MaxRows)
            .ToListAsync(cancellationToken);

        return revisits.Select(item => (object)new
        {
            Requested = Show(item.RequestedDateUtc),
            OriginalRequest = item.OriginalServiceRequest?.ServiceRequestNumber ?? string.Empty,
            Type = item.RevisitType.ToString(),
            Status = item.CurrentStatus.ToString(),
            Issue = item.IssueSummary,
            Charge = item.ChargeAmount,
        }).ToArray();
    }

    private static string Judge(DateTime raisedUtc, DateTime? doneUtc, TimeSpan limit, DateTime nowUtc)
    {
        if (doneUtc.HasValue)
        {
            return doneUtc.Value - raisedUtc <= limit ? "Yes" : "No";
        }

        return nowUtc - raisedUtc <= limit ? "Not yet" : "No";
    }

    private static string Show(DateTime utc) => (utc + IndiaOffset).ToString("dd MMM yyyy, hh:mm tt");
}

public sealed record OperationalReportResponse(string Title, DateTime GeneratedAt, IReadOnlyCollection<object> Rows);
