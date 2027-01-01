using Coolzo.Application.Common.Interfaces;
using Coolzo.Domain.Entities;
using Coolzo.Persistence.Context;
using Microsoft.EntityFrameworkCore;

namespace Coolzo.Persistence.Repositories;

public sealed class JobReportReviewRepository : IJobReportReviewRepository
{
    private readonly CoolzoDbContext _dbContext;

    public JobReportReviewRepository(CoolzoDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public Task<JobReport?> GetJobReportForUpdateAsync(long jobReportId, CancellationToken cancellationToken)
    {
        return _dbContext.JobReports
            .Include(entity => entity.Reviews)
            .FirstOrDefaultAsync(entity => entity.JobReportId == jobReportId && !entity.IsDeleted, cancellationToken);
    }

    public Task AddAsync(JobReportReview review, CancellationToken cancellationToken)
    {
        return _dbContext.JobReportReviews.AddAsync(review, cancellationToken).AsTask();
    }
}
