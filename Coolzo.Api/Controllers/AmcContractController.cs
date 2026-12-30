using Coolzo.Contracts.Common;
using Coolzo.Contracts.Responses.Amc;
using Coolzo.Domain.Entities;
using Coolzo.Domain.Enums;
using Coolzo.Persistence.Context;
using Coolzo.Shared.Constants;
using Coolzo.Shared.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Coolzo.Api.Controllers;

// Office view of AMC contracts across customers. It carries names and phone numbers,
// so it needs the permission that assigns contracts, not only amc.read.
[Authorize(Policy = PermissionNames.AmcAssign)]
[Route("api/amc")]
public sealed class AmcContractController : ApiControllerBase
{
    private const int ExpiringWithinDays = 30;
    private const int MaxRows = 500;

    private readonly CoolzoDbContext _dbContext;

    public AmcContractController(CoolzoDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    [HttpGet("contracts")]
    [ProducesResponseType(typeof(ApiResponse<IReadOnlyCollection<AmcContractResponse>>), StatusCodes.Status200OK)]
    public async Task<ActionResult<ApiResponse<IReadOnlyCollection<AmcContractResponse>>>> GetContractsAsync(
        CancellationToken cancellationToken)
    {
        var contracts = await Query()
            .OrderByDescending(item => item.StartDateUtc)
            .Take(MaxRows)
            .ToListAsync(cancellationToken);

        return Success((IReadOnlyCollection<AmcContractResponse>)contracts.Select(Map).ToArray());
    }

    [HttpGet("contracts/{customerAmcId:long}")]
    [ProducesResponseType(typeof(ApiResponse<AmcContractResponse>), StatusCodes.Status200OK)]
    public async Task<ActionResult<ApiResponse<AmcContractResponse>>> GetContractAsync(
        [FromRoute] long customerAmcId,
        CancellationToken cancellationToken)
    {
        var contract = await Query().FirstOrDefaultAsync(item => item.CustomerAmcId == customerAmcId, cancellationToken);

        return contract is null ? NotFound() : Success(Map(contract));
    }

    [HttpGet("contracts/{customerAmcId:long}/visits")]
    [ProducesResponseType(typeof(ApiResponse<IReadOnlyCollection<AmcContractVisitResponse>>), StatusCodes.Status200OK)]
    public async Task<ActionResult<ApiResponse<IReadOnlyCollection<AmcContractVisitResponse>>>> GetContractVisitsAsync(
        [FromRoute] long customerAmcId,
        CancellationToken cancellationToken)
    {
        var contract = await Query().FirstOrDefaultAsync(item => item.CustomerAmcId == customerAmcId, cancellationToken);

        return contract is null ? NotFound() : Success(Map(contract).Visits);
    }

    [HttpGet("visits")]
    [ProducesResponseType(typeof(ApiResponse<IReadOnlyCollection<AmcContractVisitResponse>>), StatusCodes.Status200OK)]
    public async Task<ActionResult<ApiResponse<IReadOnlyCollection<AmcContractVisitResponse>>>> GetVisitsAsync(
        CancellationToken cancellationToken)
    {
        var contracts = await Query()
            .OrderByDescending(item => item.StartDateUtc)
            .Take(MaxRows)
            .ToListAsync(cancellationToken);
        var visits = contracts.SelectMany(item => Map(item).Visits).OrderBy(visit => visit.ScheduledDate).ToArray();

        return Success((IReadOnlyCollection<AmcContractVisitResponse>)visits);
    }

    // Contracts that ended or end within the next 30 days and are not cancelled.
    [HttpGet("renewals")]
    [ProducesResponseType(typeof(ApiResponse<IReadOnlyCollection<AmcContractResponse>>), StatusCodes.Status200OK)]
    public async Task<ActionResult<ApiResponse<IReadOnlyCollection<AmcContractResponse>>>> GetRenewalsAsync(
        CancellationToken cancellationToken)
    {
        var until = DateTime.UtcNow.AddDays(ExpiringWithinDays);
        var contracts = await Query()
            .Where(item => item.EndDateUtc <= until && item.CurrentStatus != AmcSubscriptionStatus.Cancelled)
            .OrderBy(item => item.EndDateUtc)
            .Take(MaxRows)
            .ToListAsync(cancellationToken);

        return Success((IReadOnlyCollection<AmcContractResponse>)contracts.Select(Map).ToArray());
    }

    private IQueryable<CustomerAmc> Query()
    {
        return _dbContext.CustomerAmcs
            .AsNoTracking()
            .AsSplitQuery()
            .Include(item => item.Customer)
            .Include(item => item.AmcPlan)
            .Include(item => item.Visits)
            .Where(item => !item.IsDeleted);
    }

    private static AmcContractResponse Map(CustomerAmc contract)
    {
        var id = contract.CustomerAmcId.ToString();
        var number = $"AMC-{contract.CustomerAmcId:D5}";
        var customerName = contract.Customer?.CustomerName ?? string.Empty;
        var visits = contract.Visits
            .Where(visit => !visit.IsDeleted)
            .OrderBy(visit => visit.VisitNumber)
            .Select(visit => new AmcContractVisitResponse(
                visit.AmcVisitScheduleId.ToString(),
                visit.VisitNumber,
                contract.TotalVisitCount,
                visit.ScheduledDate.ToString("yyyy-MM-dd"),
                string.Empty,
                visit.CurrentStatus switch
                {
                    AmcVisitStatus.Requested => "pending",
                    _ => visit.CurrentStatus.ToString().ToLowerInvariant()
                },
                visit.ServiceRequestId?.ToString(),
                visit.CompletedDateUtc,
                visit.VisitRemarks,
                id,
                number,
                customerName))
            .ToArray();

        return new AmcContractResponse(
            id,
            number,
            ResolveStatus(contract),
            contract.AmcPlan?.PlanName ?? string.Empty,
            contract.CustomerId.ToString(),
            customerName,
            contract.Customer?.MobileNumber ?? string.Empty,
            contract.StartDateUtc,
            contract.EndDateUtc,
            contract.DateCreated,
            contract.CreatedBy,
            contract.TotalVisitCount,
            contract.ConsumedVisitCount,
            Math.Max(contract.TotalVisitCount - contract.ConsumedVisitCount, 0),
            Array.Empty<string>(),
            contract.PriceAmount,
            visits);
    }

    private static string ResolveStatus(CustomerAmc contract)
    {
        if (contract.CurrentStatus == AmcSubscriptionStatus.Cancelled)
        {
            return "cancelled";
        }

        if (contract.EndDateUtc < DateTime.UtcNow)
        {
            return "expired";
        }

        return contract.EndDateUtc <= DateTime.UtcNow.AddDays(ExpiringWithinDays) ? "expiring_soon" : "active";
    }
}
