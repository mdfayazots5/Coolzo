using Coolzo.Api.Filters;
using Coolzo.Application.Features.Analytics.Queries.GetRevenueAnalytics;
using Coolzo.Application.Features.Billing.Queries.GetAccountsReceivableDashboard;
using Coolzo.Application.Features.Reporting.Queries.GetReportByDateRange;
using Coolzo.Application.Features.Reporting.Queries.GetReportExport;
using Coolzo.Contracts.Common;
using Coolzo.Contracts.Responses.Analytics;
using Coolzo.Shared.Constants;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Coolzo.Api.Controllers;

[Authorize(Policy = PermissionNames.ReportRead)]
[Route("api/reports")]
public sealed class ReportController : ApiControllerBase
{
    private readonly ISender _sender;

    public ReportController(ISender sender)
    {
        _sender = sender;
    }

    [DenyRoles(RoleNames.MarketingManager, RoleNames.InventoryManager)]
    [HttpGet("finance-dashboard")]
    [ProducesResponseType(typeof(ApiResponse<FinanceDashboardKpiResponse>), StatusCodes.Status200OK)]
    public async Task<ActionResult<ApiResponse<FinanceDashboardKpiResponse>>> GetFinanceDashboardAsync(
        CancellationToken cancellationToken)
    {
        var today = DateOnly.FromDateTime(DateTime.UtcNow);
        var yearStart = new DateOnly(today.Year, 1, 1);
        var monthStart = new DateOnly(today.Year, today.Month, 1);
        var weekStart = today.AddDays(-(((int)today.DayOfWeek + 6) % 7));

        // Daily points from the start of the year (or of this week, when it began last year).
        var daily = await _sender.Send(
            new GetRevenueAnalyticsQuery(weekStart < yearStart ? weekStart : yearStart, today, "day", null),
            cancellationToken);
        var todays = await _sender.Send(new GetRevenueAnalyticsQuery(today, today, "day", null), cancellationToken);
        var recent = await _sender.Send(new GetRevenueAnalyticsQuery(null, null, "month", null), cancellationToken);
        var receivables = await _sender.Send(new GetAccountsReceivableDashboardQuery(), cancellationToken);

        decimal Since(DateOnly start) => daily.RevenueTrends
            .Where(item => string.CompareOrdinal(item.PeriodStartDate, start.ToString("yyyy-MM-dd")) >= 0)
            .Sum(item => item.Value);

        var response = new FinanceDashboardKpiResponse(
            todays.TotalRevenue,
            Since(weekStart),
            Since(monthStart),
            Since(yearStart),
            // Over the last 30 days.
            recent.TotalRevenue <= 0 ? 0m : Math.Round((recent.PaidRevenue / recent.TotalRevenue) * 100m, 2),
            receivables.TotalOutstanding,
            // Days to collect is not calculated; the field stays for the contract.
            0,
            (int)todays.InvoiceCount);

        return Success(response);
    }

    [DenyRoles(RoleNames.MarketingManager, RoleNames.InventoryManager)]
    [HttpGet("revenue")]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status200OK)]
    public async Task<ActionResult<ApiResponse<object>>> GetRevenueAsync(
        [FromQuery] string? period,
        [FromQuery] string? breakdown,
        CancellationToken cancellationToken)
    {
        // The admin app asks for daily, weekly or monthly; the report rule uses day, week or month.
        var trendBy = period?.Trim().ToLowerInvariant() switch
        {
            "daily" => "day",
            "weekly" => "week",
            null or "" or "monthly" => "month",
            _ => period
        };
        var revenue = await _sender.Send(new GetRevenueAnalyticsQuery(null, null, trendBy, null), cancellationToken);

        if (string.Equals(breakdown, "serviceType", StringComparison.OrdinalIgnoreCase))
        {
            var breakdownResponse = revenue.RevenueByService
                .Select(item => new FinanceRevenueBreakdownResponse(item.Label, item.Value))
                .ToArray();

            return Success<object>(breakdownResponse);
        }

        var trendResponse = revenue.RevenueTrends
            .Select(item => new FinanceRevenueTrendResponse(
                item.PeriodLabel,
                item.Value,
                // No revenue target is stored. The field stays for the contract; 0 means none.
                0m))
            .ToArray();

        return Success<object>(trendResponse);
    }

    [DenyRoles(RoleNames.MarketingManager, RoleNames.InventoryManager)]
    [HttpGet("collection-efficiency")]
    [ProducesResponseType(typeof(ApiResponse<IReadOnlyCollection<FinanceCollectionEfficiencyResponse>>), StatusCodes.Status200OK)]
    public async Task<ActionResult<ApiResponse<IReadOnlyCollection<FinanceCollectionEfficiencyResponse>>>> GetCollectionEfficiencyAsync(
        CancellationToken cancellationToken)
    {
        var revenue = await _sender.Send(new GetRevenueAnalyticsQuery(null, null, "month", null), cancellationToken);
        var receivables = await _sender.Send(new GetAccountsReceivableDashboardQuery(), cancellationToken);
        var totalRevenue = revenue.TotalRevenue <= 0 ? 1m : revenue.TotalRevenue;
        var collectionRate = Math.Round((revenue.PaidRevenue / totalRevenue) * 100m, 2);
        var outstandingRatio = Math.Round((revenue.OutstandingRevenue / totalRevenue) * 100m, 2);
        var currentBucket = receivables.Aging.FirstOrDefault(item => string.Equals(item.Label, "0-30 Days", StringComparison.OrdinalIgnoreCase))?.Amount ?? 0m;
        var overdueBucket = receivables.Aging
            .Where(item => !string.Equals(item.Label, "0-30 Days", StringComparison.OrdinalIgnoreCase))
            .Sum(item => item.Amount);
        var totalOutstanding = receivables.TotalOutstanding <= 0 ? 1m : receivables.TotalOutstanding;

        var response = new[]
        {
            new FinanceCollectionEfficiencyResponse("Collection Rate", collectionRate),
            new FinanceCollectionEfficiencyResponse("Current Bucket Recovery", Math.Round((currentBucket / totalOutstanding) * 100m, 2)),
            new FinanceCollectionEfficiencyResponse("Overdue Exposure", Math.Round((overdueBucket / totalOutstanding) * 100m, 2)),
            new FinanceCollectionEfficiencyResponse("Outstanding Ratio", outstandingRatio),
        };

        return Success<IReadOnlyCollection<FinanceCollectionEfficiencyResponse>>(response);
    }

    [DenyRoles(RoleNames.MarketingManager, RoleNames.InventoryManager)]
    [HttpGet("date-range")]
    [ProducesResponseType(typeof(ApiResponse<DateRangeReportResponse>), StatusCodes.Status200OK)]
    public async Task<ActionResult<ApiResponse<DateRangeReportResponse>>> GetDateRangeAsync(
        [FromQuery] DateOnly? dateFrom,
        [FromQuery] DateOnly? dateTo,
        [FromQuery] string? trendBy,
        CancellationToken cancellationToken)
    {
        var response = await _sender.Send(
            new GetReportByDateRangeQuery(dateFrom, dateTo, trendBy),
            cancellationToken);

        return Success(response);
    }

    [DenyRoles(RoleNames.MarketingManager, RoleNames.InventoryManager)]
    [HttpGet("export")]
    [ProducesResponseType(typeof(ApiResponse<ReportExportResponse>), StatusCodes.Status200OK)]
    public async Task<ActionResult<ApiResponse<ReportExportResponse>>> ExportAsync(
        [FromQuery] DateOnly? dateFrom,
        [FromQuery] DateOnly? dateTo,
        [FromQuery] string? trendBy,
        [FromQuery] string? format,
        CancellationToken cancellationToken)
    {
        var response = await _sender.Send(
            new GetReportExportQuery(dateFrom, dateTo, trendBy, format),
            cancellationToken);

        return Success(response);
    }
}

public sealed record FinanceDashboardKpiResponse(
    decimal RevenueToday,
    decimal RevenueThisWeek,
    decimal RevenueThisMonth,
    decimal RevenueYtd,
    decimal CollectionRate,
    decimal OutstandingReceivables,
    int AvgDaysToCollect,
    int NewInvoicesToday);

public sealed record FinanceRevenueTrendResponse(
    string Period,
    decimal Amount,
    decimal Target);

public sealed record FinanceRevenueBreakdownResponse(
    string Type,
    decimal Amount);

public sealed record FinanceCollectionEfficiencyResponse(
    string Label,
    decimal Value);
