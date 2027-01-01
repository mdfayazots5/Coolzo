namespace Coolzo.Contracts.Responses.Billing;

public sealed record InvoiceVersionResponse(
    long InvoiceVersionId,
    int VersionNumber,
    string ChangeType,
    string Reason,
    decimal PreviousGrandTotalAmount,
    decimal NewGrandTotalAmount,
    string ChangedBy,
    DateTime ChangedOnUtc,
    string PreviousSnapshotJson);
