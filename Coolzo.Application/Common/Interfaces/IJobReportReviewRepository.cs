using Coolzo.Domain.Entities;

namespace Coolzo.Application.Common.Interfaces;

public interface IJobReportReviewRepository
{
    Task<JobReport?> GetJobReportForUpdateAsync(long jobReportId, CancellationToken cancellationToken);

    Task AddAsync(JobReportReview review, CancellationToken cancellationToken);
}
