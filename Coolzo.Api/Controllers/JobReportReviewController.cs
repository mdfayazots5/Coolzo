using Coolzo.Api.Filters;
using Coolzo.Application.Features.QualityReview;
using Coolzo.Contracts.Common;
using Coolzo.Domain.Enums;
using Coolzo.Shared.Constants;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Coolzo.Api.Controllers;

[Route("api/job-reports/{id:long}")]
[DenyRoles(RoleNames.Technician, RoleNames.Helper, RoleNames.Customer)]
[Authorize(Policy = PermissionNames.ServiceRequestUpdate)]
public sealed class JobReportReviewController : ApiControllerBase
{
    private readonly ISender _sender;

    public JobReportReviewController(ISender sender)
    {
        _sender = sender;
    }

    [HttpPatch("approve")]
    public async Task<ActionResult<ApiResponse<string>>> ApproveAsync(long id, [FromBody] JobReportReviewRequest request, CancellationToken cancellationToken)
    {
        var response = await _sender.Send(new ReviewJobReportCommand(id, JobReportReviewStatus.Approved, request.Notes), cancellationToken);

        return Success(response, "Job report approved.");
    }

    [HttpPatch("flag")]
    public async Task<ActionResult<ApiResponse<string>>> FlagAsync(long id, [FromBody] JobReportReviewRequest request, CancellationToken cancellationToken)
    {
        var response = await _sender.Send(new ReviewJobReportCommand(id, JobReportReviewStatus.Flagged, request.Notes), cancellationToken);

        return Success(response, "Job report flagged.");
    }
}

public sealed record JobReportReviewRequest(string? Notes);
