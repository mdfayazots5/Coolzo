namespace Coolzo.Contracts.Responses.Office;

public sealed record OfficeEquipmentResponse(
    string Id,
    string EquipmentId,
    string Brand,
    string Model,
    string Type,
    string Capacity,
    string SerialNumber,
    int InstallationYear,
    string CustomerId,
    string CustomerName,
    string LocationLabel,
    string ZoneId,
    string? LastServiceDate,
    bool IsUnderAMC,
    string? AmcContractId,
    IReadOnlyCollection<string> ServiceHistory);

public sealed record OfficeChecklistItemResponse(string Task, string Status, string Notes);

public sealed record OfficePartUsedResponse(string Name, decimal Qty, decimal Cost);

public sealed record OfficePhotoResponse(string Url, string Type, string Caption);

public sealed record OfficeJobReportResponse(
    string Id,
    string SrId,
    string SrNumber,
    string TechnicianId,
    string TechnicianName,
    string ServiceType,
    DateTime SubmissionTime,
    IReadOnlyCollection<OfficeChecklistItemResponse> Checklist,
    string Observations,
    IReadOnlyCollection<OfficePartUsedResponse> PartsUsed,
    IReadOnlyCollection<OfficePhotoResponse> Photos,
    string CustomerSignature,
    decimal QualityScore,
    bool Reviewed,
    string Status,
    string? ReviewedBy,
    string? ReviewNotes,
    IReadOnlyCollection<OfficeReportReviewResponse> ReviewHistory);

public sealed record OfficeReportReviewResponse(string Status, string Reason, string ReviewedBy, DateTime ReviewedOnUtc);

public sealed record TechnicianScoreResponse(string Name, int Score);

public sealed record JobQualityResponse(
    int ReportCount,
    int AvgChecklistCompletion,
    decimal AvgPhotoCount,
    int SignatureRate,
    IReadOnlyCollection<TechnicianScoreResponse> TechnicianPerformance);

public sealed record OfficePaymentResponse(
    string Id,
    string PaymentId,
    string InvoiceId,
    string InvoiceNumber,
    string CustomerId,
    string CustomerName,
    decimal Amount,
    string Method,
    string Status,
    DateTime Date,
    string GatewayTransactionId,
    string ReferenceNumber,
    string Notes);

public sealed record OfficeReceiptResponse(
    string Id,
    string PaymentId,
    string InvoiceId,
    string InvoiceNumber,
    string ReceiptNumber,
    decimal Amount,
    DateTime GeneratedAt,
    string CustomerName);

public sealed record TaxLiabilityResponse(
    decimal TotalGst,
    decimal LaborGst,
    decimal PartsGst,
    IReadOnlyCollection<string> HsnBreakdown);

public sealed record AmcPerformanceResponse(
    int ActiveContracts,
    int ExpiringSoon,
    int CancelledContracts,
    int NewEnrollments,
    int RenewalRate,
    decimal Revenue,
    int VisitCompletionRate);
