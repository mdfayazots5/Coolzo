using Coolzo.Domain.Enums;

namespace Coolzo.Domain.Entities;

// Insert only: the rows are the status history, and the newest one is the current status.
public sealed class JobReportReview : AuditableEntity
{
    public long JobReportReviewId { get; set; }

    public long JobReportId { get; set; }

    public JobReportReviewStatus PreviousStatus { get; set; }

    public JobReportReviewStatus ReviewStatus { get; set; }

    public string Reason { get; set; } = string.Empty;

    public long? ReviewedByUserId { get; set; }

    public DateTime ReviewedOnUtc { get; set; }

    public JobReport? JobReport { get; set; }
}
