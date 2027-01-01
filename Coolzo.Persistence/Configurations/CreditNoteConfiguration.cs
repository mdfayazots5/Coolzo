using Coolzo.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Coolzo.Persistence.Configurations;

public sealed class CreditNoteConfiguration : IEntityTypeConfiguration<CreditNote>
{
    public void Configure(EntityTypeBuilder<CreditNote> builder)
    {
        builder.ToTable("tblCreditNote");
        builder.HasKey(entity => entity.CreditNoteId).HasName("PK_tblCreditNote_CreditNoteId");
        builder.Property(entity => entity.CreditNoteId).ValueGeneratedOnAdd();
        builder.Property(entity => entity.CreditNoteNumber).HasMaxLength(64).IsRequired();
        builder.Property(entity => entity.TaxableAmount).HasColumnType("numeric(18,2)");
        builder.Property(entity => entity.TaxAmount).HasColumnType("numeric(18,2)");
        builder.Property(entity => entity.TotalAmount).HasColumnType("numeric(18,2)");
        builder.Property(entity => entity.Reason).HasMaxLength(256).IsRequired();

        builder.HasOne(entity => entity.InvoiceHeader)
            .WithMany(invoice => invoice.CreditNotes)
            .HasForeignKey(entity => entity.InvoiceHeaderId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasIndex(entity => entity.CreditNoteNumber)
            .IsUnique()
            .HasDatabaseName("UK_tblCreditNote_CreditNoteNumber");
        builder.HasIndex(entity => entity.InvoiceHeaderId)
            .HasDatabaseName("IDX_tblCreditNote_InvoiceHeaderId");

        builder.ConfigureAuditColumns();
    }
}
