using Coolzo.Application.Common.Interfaces;
using Coolzo.Domain.Entities;
using Coolzo.Domain.Enums;
using Coolzo.Shared.Constants;
using Coolzo.Shared.Exceptions;
using Coolzo.Shared.Models;
using FluentValidation;
using MediatR;

namespace Coolzo.Application.Features.QualityReview;

public sealed record ReviewJobReportCommand(
    long JobReportId,
    JobReportReviewStatus ReviewStatus,
    string? Reason) : IRequest<string>;

public sealed class ReviewJobReportCommandValidator : AbstractValidator<ReviewJobReportCommand>
{
    public ReviewJobReportCommandValidator()
    {
        RuleFor(request => request.JobReportId).GreaterThan(0);
        RuleFor(request => request.ReviewStatus).Must(status => status != JobReportReviewStatus.PendingReview);
        RuleFor(request => request.Reason).MaximumLength(512);
        RuleFor(request => request.Reason)
            .NotEmpty()
            .When(request => request.ReviewStatus == JobReportReviewStatus.Flagged)
            .WithMessage("Enter why this report is flagged.");
    }
}

public sealed class ReviewJobReportCommandHandler : IRequestHandler<ReviewJobReportCommand, string>
{
    private readonly IAuditLogRepository _auditLogRepository;
    private readonly ICurrentDateTime _currentDateTime;
    private readonly ICurrentUserContext _currentUserContext;
    private readonly IJobReportReviewRepository _repository;
    private readonly IUnitOfWork _unitOfWork;

    public ReviewJobReportCommandHandler(
        IJobReportReviewRepository repository,
        IAuditLogRepository auditLogRepository,
        IUnitOfWork unitOfWork,
        ICurrentDateTime currentDateTime,
        ICurrentUserContext currentUserContext)
    {
        _repository = repository;
        _auditLogRepository = auditLogRepository;
        _unitOfWork = unitOfWork;
        _currentDateTime = currentDateTime;
        _currentUserContext = currentUserContext;
    }

    public async Task<string> Handle(ReviewJobReportCommand request, CancellationToken cancellationToken)
    {
        var report = await _repository.GetJobReportForUpdateAsync(request.JobReportId, cancellationToken)
            ?? throw new AppException(ErrorCodes.NotFound, "The job report could not be found.", 404);
        var previous = report.Reviews
            .Where(item => !item.IsDeleted)
            .OrderByDescending(item => item.JobReportReviewId)
            .Select(item => item.ReviewStatus)
            .FirstOrDefault();

        if (previous == request.ReviewStatus && request.ReviewStatus == JobReportReviewStatus.Approved)
        {
            throw new AppException(ErrorCodes.ValidationFailure, "This report is already approved.", 409);
        }

        var now = _currentDateTime.UtcNow;

        await _repository.AddAsync(
            new JobReportReview
            {
                JobReportId = report.JobReportId,
                PreviousStatus = previous,
                ReviewStatus = request.ReviewStatus,
                Reason = request.Reason?.Trim() ?? string.Empty,
                ReviewedByUserId = _currentUserContext.UserId,
                ReviewedOnUtc = now,
                BranchId = report.BranchId,
                CreatedBy = _currentUserContext.UserName,
                DateCreated = now,
                IPAddress = _currentUserContext.IPAddress
            },
            cancellationToken);

        report.IsQualityReviewed = true;
        report.UpdatedBy = _currentUserContext.UserName;
        report.LastUpdated = now;

        await _auditLogRepository.AddAsync(
            new AuditLog
            {
                UserId = _currentUserContext.UserId,
                ActionName = request.ReviewStatus == JobReportReviewStatus.Approved ? "ApproveJobReport" : "FlagJobReport",
                EntityName = nameof(JobReport),
                EntityId = report.JobReportId.ToString(),
                TraceId = _currentUserContext.TraceId,
                StatusName = "Success",
                OldValues = previous.ToString(),
                NewValues = request.ReviewStatus.ToString(),
                CreatedBy = _currentUserContext.UserName,
                DateCreated = now,
                IPAddress = _currentUserContext.IPAddress
            },
            cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return request.ReviewStatus.ToString();
    }
}
