using Coolzo.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Coolzo.Persistence.Configurations;

public sealed class InvoiceVersionConfiguration : IEntityTypeConfiguration<InvoiceVersion>
{
    public void Configure(EntityTypeBuilder<InvoiceVersion> builder)
    {
        builder.ToTable("tblInvoiceVersion");
        builder.HasKey(entity => entity.InvoiceVersionId).HasName("PK_tblInvoiceVersion_InvoiceVersionId");
        builder.Property(entity => entity.InvoiceVersionId).ValueGeneratedOnAdd();
        builder.Property(entity => entity.ChangeType).HasConversion<int>();
        builder.Property(entity => entity.Reason).HasMaxLength(256).IsRequired();
        builder.Property(entity => entity.PreviousGrandTotalAmount).HasColumnType("numeric(18,2)");
        builder.Property(entity => entity.NewGrandTotalAmount).HasColumnType("numeric(18,2)");
        builder.Property(entity => entity.SnapshotJson).IsRequired();

        builder.HasOne(entity => entity.InvoiceHeader)
            .WithMany()
            .HasForeignKey(entity => entity.InvoiceHeaderId)
            .OnDelete(DeleteBehavior.Restrict);

        // Also stops two people saving the same version at once.
        builder.HasIndex(entity => new { entity.InvoiceHeaderId, entity.VersionNumber })
            .IsUnique()
            .HasDatabaseName("UK_tblInvoiceVersion_InvoiceHeaderId_VersionNumber");

        builder.ConfigureAuditColumns();
    }
}
