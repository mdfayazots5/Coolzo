namespace Coolzo.Contracts.Responses.Amc;

public sealed record AmcContractResponse(
    string Id,
    string ContractNumber,
    string Status,
    string PlanType,
    string CustomerId,
    string CustomerName,
    string CustomerPhone,
    DateTime StartDate,
    DateTime EndDate,
    DateTime EnrollmentDate,
    string EnrolledBy,
    int TotalVisits,
    int CompletedVisits,
    int RemainingVisits,
    IReadOnlyCollection<string> EquipmentIds,
    decimal Fee,
    IReadOnlyCollection<AmcContractVisitResponse> Visits);

public sealed record AmcContractVisitResponse(
    string Id,
    int VisitNumber,
    int TotalVisits,
    string ScheduledDate,
    string ScheduledSlot,
    string Status,
    string? LinkedSRId,
    DateTime? CompletedAt,
    string Notes,
    string ContractId,
    string ContractNumber,
    string CustomerName);
