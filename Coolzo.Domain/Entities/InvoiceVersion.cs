using Coolzo.Domain.Enums;

namespace Coolzo.Domain.Entities;

// What the invoice looked like before a change.
public sealed class InvoiceVersion : AuditableEntity
{
    public long InvoiceVersionId { get; set; }

    public long InvoiceHeaderId { get; set; }

    public int VersionNumber { get; set; }

    public InvoiceChangeType ChangeType { get; set; }

    public string Reason { get; set; } = string.Empty;

    public decimal PreviousGrandTotalAmount { get; set; }

    public decimal NewGrandTotalAmount { get; set; }

    public string SnapshotJson { get; set; } = string.Empty;

    public long? ChangedByUserId { get; set; }

    public DateTime ChangedOnUtc { get; set; }

    public InvoiceHeader? InvoiceHeader { get; set; }
}
