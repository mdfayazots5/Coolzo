using Coolzo.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Coolzo.Persistence.Configurations;

public sealed class TechnicianDocumentFileConfiguration : IEntityTypeConfiguration<TechnicianDocumentFile>
{
    public void Configure(EntityTypeBuilder<TechnicianDocumentFile> builder)
    {
        builder.ToTable("tblTechnicianDocumentFile");
        builder.HasKey(entity => entity.TechnicianDocumentFileId).HasName("PK_tblTechnicianDocumentFile_TechnicianDocumentFileId");
        builder.Property(entity => entity.TechnicianDocumentFileId).ValueGeneratedOnAdd();
        builder.Property(entity => entity.FileName).HasMaxLength(256).IsRequired();
        builder.Property(entity => entity.ContentType).HasMaxLength(64).IsRequired();
        builder.Property(entity => entity.FileContent).IsRequired();

        builder.HasOne(entity => entity.TechnicianDocument)
            .WithMany()
            .HasForeignKey(entity => entity.TechnicianDocumentId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasIndex(entity => entity.TechnicianDocumentId)
            .HasDatabaseName("IDX_tblTechnicianDocumentFile_TechnicianDocumentId");

        builder.ConfigureAuditColumns();
    }
}
