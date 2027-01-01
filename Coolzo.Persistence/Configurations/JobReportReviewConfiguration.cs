using Coolzo.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Coolzo.Persistence.Configurations;

public sealed class JobReportReviewConfiguration : IEntityTypeConfiguration<JobReportReview>
{
    public void Configure(EntityTypeBuilder<JobReportReview> builder)
    {
        builder.ToTable("tblJobReportReview");
        builder.HasKey(entity => entity.JobReportReviewId).HasName("PK_tblJobReportReview_JobReportReviewId");
        builder.Property(entity => entity.JobReportReviewId).ValueGeneratedOnAdd();
        builder.Property(entity => entity.PreviousStatus).HasConversion<int>();
        builder.Property(entity => entity.ReviewStatus).HasConversion<int>();
        builder.Property(entity => entity.Reason).HasMaxLength(512).IsRequired();

        builder.HasOne(entity => entity.JobReport)
            .WithMany(report => report.Reviews)
            .HasForeignKey(entity => entity.JobReportId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasIndex(entity => new { entity.JobReportId, entity.ReviewedOnUtc })
            .HasDatabaseName("IDX_tblJobReportReview_JobReportId_ReviewedOnUtc");

        builder.ConfigureAuditColumns();
    }
}
