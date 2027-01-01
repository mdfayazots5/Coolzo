namespace Coolzo.Domain.Entities;

// Issued credit notes are never edited or deleted.
public sealed class CreditNote : AuditableEntity
{
    public long CreditNoteId { get; set; }

    public string CreditNoteNumber { get; set; } = string.Empty;

    public long InvoiceHeaderId { get; set; }

    public decimal TaxableAmount { get; set; }

    public decimal TaxAmount { get; set; }

    public decimal TotalAmount { get; set; }

    public string Reason { get; set; } = string.Empty;

    public long? IssuedByUserId { get; set; }

    public DateTime IssuedOnUtc { get; set; }

    public InvoiceHeader? InvoiceHeader { get; set; }
}
