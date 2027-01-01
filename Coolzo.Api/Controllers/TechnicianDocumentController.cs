using Coolzo.Api.Filters;
using Coolzo.Application.Features.DocumentFiles;
using Coolzo.Application.Features.GapPhaseE.TechnicianOnboarding;
using Coolzo.Shared.Exceptions;
using Coolzo.Contracts.Common;
using Coolzo.Contracts.Requests.GapPhaseA;
using Coolzo.Contracts.Requests.GapPhaseE;
using Coolzo.Contracts.Responses.GapPhaseE;
using Coolzo.Shared.Constants;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Coolzo.Api.Controllers;

[Authorize]
[Route("api/technicians/{technicianId:long}/documents")]
public sealed class TechnicianDocumentController : ApiControllerBase
{
    private readonly ISender _sender;

    public TechnicianDocumentController(ISender sender)
    {
        _sender = sender;
    }

    [Authorize(Policy = PermissionNames.UserUpdate)]
    [HttpPost]
    [ProducesResponseType(typeof(ApiResponse<TechnicianOnboardingDetailResponse>), StatusCodes.Status200OK)]
    public async Task<ActionResult<ApiResponse<TechnicianOnboardingDetailResponse>>> UploadAsync(
        [FromRoute] long technicianId,
        [FromBody] UploadTechnicianDocumentsRequest request,
        CancellationToken cancellationToken)
    {
        var response = await _sender.Send(new UploadTechnicianDocumentsPhaseECommand(technicianId, request.Documents), cancellationToken);
        return Success(response, "Technician documents uploaded successfully.");
    }

    [Authorize(Policy = PermissionNames.TechnicianRead)]
    [HttpGet]
    [ProducesResponseType(typeof(ApiResponse<IReadOnlyCollection<TechnicianDocumentDetailResponse>>), StatusCodes.Status200OK)]
    public async Task<ActionResult<ApiResponse<IReadOnlyCollection<TechnicianDocumentDetailResponse>>>> GetListAsync(
        [FromRoute] long technicianId,
        CancellationToken cancellationToken)
    {
        var response = await _sender.Send(new GetTechnicianDocumentListQuery(technicianId), cancellationToken);
        return Success(response);
    }

    [Authorize(Policy = PermissionNames.UserUpdate)]
    [HttpPost("{documentId:long}/file")]
    [RequestSizeLimit(DocumentFileRules.MaxBytes + 64 * 1024)]
    public async Task<ActionResult<ApiResponse<string>>> UploadFileAsync(
        [FromRoute] long technicianId,
        [FromRoute] long documentId,
        IFormFile? file,
        CancellationToken cancellationToken)
    {
        if (file is not null && file.Length > DocumentFileRules.MaxBytes)
        {
            throw new AppException(ErrorCodes.ValidationFailure, "The file must be 2 MB or smaller.", 400);
        }

        using var content = new MemoryStream();

        if (file is not null)
        {
            await file.CopyToAsync(content, cancellationToken);
        }

        var response = await _sender.Send(
            new UploadDocumentFileCommand(technicianId, documentId, file?.FileName, content.ToArray()),
            cancellationToken);

        return Success(response, "File uploaded.");
    }

    // Identity papers: office staff only, never another technician, helper or customer.
    [DenyRoles(RoleNames.Technician, RoleNames.Helper, RoleNames.Customer)]
    [Authorize(Policy = PermissionNames.TechnicianRead)]
    [HttpGet("{documentId:long}/file")]
    public async Task<IActionResult> DownloadFileAsync(
        [FromRoute] long technicianId,
        [FromRoute] long documentId,
        CancellationToken cancellationToken)
    {
        var file = await _sender.Send(new GetDocumentFileQuery(technicianId, documentId), cancellationToken);
        Response.Headers["X-Content-Type-Options"] = "nosniff";
        Response.Headers.CacheControl = "no-store";

        return File(file.FileContent, file.ContentType, file.FileName);
    }

    [Authorize(Policy = PermissionNames.UserUpdate)]
    [HttpPost("{documentId:long}/verify")]
    [ProducesResponseType(typeof(ApiResponse<IReadOnlyCollection<TechnicianDocumentDetailResponse>>), StatusCodes.Status200OK)]
    public async Task<ActionResult<ApiResponse<IReadOnlyCollection<TechnicianDocumentDetailResponse>>>> VerifyAsync(
        [FromRoute] long technicianId,
        [FromRoute] long documentId,
        [FromBody] VerifyTechnicianDocumentRequest request,
        CancellationToken cancellationToken)
    {
        var response = await _sender.Send(new VerifyTechnicianDocumentCommand(technicianId, documentId, request.Remarks), cancellationToken);
        return Success(response, "Technician document verified successfully.");
    }

    [Authorize(Policy = PermissionNames.UserUpdate)]
    [HttpPost("{documentId:long}/reject")]
    [ProducesResponseType(typeof(ApiResponse<IReadOnlyCollection<TechnicianDocumentDetailResponse>>), StatusCodes.Status200OK)]
    public async Task<ActionResult<ApiResponse<IReadOnlyCollection<TechnicianDocumentDetailResponse>>>> RejectAsync(
        [FromRoute] long technicianId,
        [FromRoute] long documentId,
        [FromBody] RejectTechnicianDocumentRequest request,
        CancellationToken cancellationToken)
    {
        var response = await _sender.Send(new RejectTechnicianDocumentCommand(technicianId, documentId, request.Remarks), cancellationToken);
        return Success(response, "Technician document rejected successfully.");
    }
}
