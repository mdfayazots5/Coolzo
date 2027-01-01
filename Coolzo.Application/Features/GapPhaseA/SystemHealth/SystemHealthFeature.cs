using Coolzo.Application.Common.Interfaces;
using Coolzo.Contracts.Common;
using Coolzo.Contracts.Responses.GapPhaseA;
using MediatR;
using Coolzo.Shared.Models;

namespace Coolzo.Application.Features.GapPhaseA.SystemHealth;

public sealed record GetSystemHealthSnapshotQuery() : IRequest<SystemHealthResponse>;

public sealed record GetOpenSystemAlertsQuery(int PageNumber, int PageSize) : IRequest<PagedResult<SystemAlertListItem>>;

public sealed record SystemAlertListItem(
    long SystemAlertId,
    string AlertCode,
    string AlertType,
    string Severity,
    string Message,
    string RelatedEntityName,
    string RelatedEntityId,
    DateTime? SlaDueDateUtc,
    DateTime CreatedDateUtc);

public sealed class GetOpenSystemAlertsQueryHandler : IRequestHandler<GetOpenSystemAlertsQuery, PagedResult<SystemAlertListItem>>
{
    private const int MaximumPageSize = 100;

    private readonly IGapPhaseARepository _repository;

    public GetOpenSystemAlertsQueryHandler(IGapPhaseARepository repository)
    {
        _repository = repository;
    }

    public async Task<PagedResult<SystemAlertListItem>> Handle(GetOpenSystemAlertsQuery request, CancellationToken cancellationToken)
    {
        var pageNumber = Math.Max(request.PageNumber, 1);
        var pageSize = Math.Clamp(request.PageSize, 1, MaximumPageSize);
        var alerts = await _repository.GetOpenAlertsAsync(null, cancellationToken);
        var items = alerts
            .OrderByDescending(alert => alert.Severity)
            .ThenByDescending(alert => alert.DateCreated)
            .Skip((pageNumber - 1) * pageSize)
            .Take(pageSize)
            .Select(alert => new SystemAlertListItem(
                alert.SystemAlertId,
                alert.AlertCode,
                alert.AlertType,
                alert.Severity.ToString(),
                alert.AlertMessage,
                alert.RelatedEntityName,
                alert.RelatedEntityId,
                alert.SlaDueDateUtc,
                alert.DateCreated))
            .ToArray();

        return new PagedResult<SystemAlertListItem>(items, alerts.Count, pageNumber, pageSize);
    }
}

public sealed class GetSystemHealthSnapshotQueryHandler : IRequestHandler<GetSystemHealthSnapshotQuery, SystemHealthResponse>
{
    private static readonly IReadOnlyCollection<string> RequiredTriggerCodes =
    [
        "lead.received",
        "customer.absent",
        "estimate.rejected",
        "warranty.expiry",
        "payment.reminder",
        "escalation.alert"
    ];

    private readonly IAdminConfigurationRepository _adminConfigurationRepository;
    private readonly ICurrentDateTime _currentDateTime;
    private readonly IGapPhaseARepository _repository;

    public GetSystemHealthSnapshotQueryHandler(
        IGapPhaseARepository repository,
        IAdminConfigurationRepository adminConfigurationRepository,
        ICurrentDateTime currentDateTime)
    {
        _repository = repository;
        _adminConfigurationRepository = adminConfigurationRepository;
        _currentDateTime = currentDateTime;
    }

    public async Task<SystemHealthResponse> Handle(GetSystemHealthSnapshotQuery request, CancellationToken cancellationToken)
    {
        var openAlertCount = await _repository.CountOpenAlertsAsync(cancellationToken);
        var pendingOfflineSyncCount = await _repository.CountPendingOfflineSyncItemsAsync(cancellationToken);
        var pendingWebhookRetryCount = (await _repository.GetPendingWebhookAttemptsAsync(_currentDateTime.UtcNow, cancellationToken)).Count;
        var enabledFeatureFlagCount = (await _repository.GetFeatureFlagsAsync(true, cancellationToken)).Count;
        var triggerCodes = (await _adminConfigurationRepository.SearchNotificationTriggersAsync(null, true, cancellationToken))
            .Select(trigger => trigger.TriggerCode)
            .Where(RequiredTriggerCodes.Contains)
            .OrderBy(trigger => trigger)
            .ToArray();

        var status = openAlertCount > 0 || pendingWebhookRetryCount > 0
            ? "Degraded"
            : "Healthy";

        return new SystemHealthResponse(
            status,
            openAlertCount,
            pendingOfflineSyncCount,
            pendingWebhookRetryCount,
            enabledFeatureFlagCount,
            triggerCodes);
    }
}
