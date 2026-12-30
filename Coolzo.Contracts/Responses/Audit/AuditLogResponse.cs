namespace Coolzo.Contracts.Responses.Audit;

public sealed record AuditLogResponse(
    string Id,
    DateTime Timestamp,
    string UserId,
    string UserName,
    string UserRole,
    string Action,
    string EntityType,
    string EntityId,
    string Details,
    string IpAddress);
