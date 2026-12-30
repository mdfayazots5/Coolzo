namespace Coolzo.Contracts.Responses.Warranty;

public sealed record WarrantyRecordResponse(
    long InvoiceId,
    string InvoiceNumber,
    string ServiceName,
    string CustomerName,
    DateTime CoverageStartDateUtc,
    DateTime CoverageEndDateUtc);
