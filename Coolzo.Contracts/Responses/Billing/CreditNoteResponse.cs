namespace Coolzo.Contracts.Responses.Billing;

public sealed record CreditNoteResponse(
    long CreditNoteId,
    string CreditNoteNumber,
    decimal TaxableAmount,
    decimal TaxAmount,
    decimal TotalAmount,
    string Reason,
    DateTime IssuedOnUtc,
    string IssuedBy);
