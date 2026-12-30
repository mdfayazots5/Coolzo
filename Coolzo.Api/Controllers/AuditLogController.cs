using Coolzo.Contracts.Common;
using Coolzo.Contracts.Responses.Audit;
using Coolzo.Persistence.Context;
using Coolzo.Shared.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Coolzo.Api.Controllers;

[Authorize(Policy = "AdminOnly")]
[Route("api/audit-logs")]
public sealed class AuditLogController : ApiControllerBase
{
    private const int MaxPageSize = 200;

    private readonly CoolzoDbContext _dbContext;

    public AuditLogController(CoolzoDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    // Newest first. Old and new values are not returned: they can hold personal data.
    [HttpGet]
    [ProducesResponseType(typeof(ApiResponse<IReadOnlyCollection<AuditLogResponse>>), StatusCodes.Status200OK)]
    public async Task<ActionResult<ApiResponse<IReadOnlyCollection<AuditLogResponse>>>> GetAsync(
        [FromQuery] int pageNumber = 1,
        [FromQuery] int pageSize = MaxPageSize,
        CancellationToken cancellationToken = default)
    {
        var size = Math.Clamp(pageSize, 1, MaxPageSize);
        var logs = await _dbContext.AuditLogs
            .AsNoTracking()
            .Where(item => !item.IsDeleted)
            .OrderByDescending(item => item.DateCreated)
            .Skip((Math.Max(pageNumber, 1) - 1) * size)
            .Take(size)
            .ToListAsync(cancellationToken);
        var response = logs
            .Select(item => new AuditLogResponse(
                item.AuditLogId.ToString(),
                item.DateCreated,
                item.UserId?.ToString() ?? string.Empty,
                item.CreatedBy,
                string.Empty,
                Category(item.ActionName),
                item.EntityName,
                item.EntityId,
                $"{item.ActionName}: {item.StatusName}",
                item.IPAddress))
            .ToArray();

        return Success((IReadOnlyCollection<AuditLogResponse>)response);
    }

    // The admin screen filters on a few kinds; the exact action name is in Details.
    private static string Category(string actionName)
    {
        bool Starts(params string[] prefixes) =>
            prefixes.Any(prefix => actionName.StartsWith(prefix, StringComparison.OrdinalIgnoreCase));

        if (Starts("Login", "Logout", "SignIn", "SignOut")) return "login";
        if (Starts("Create", "Add", "Register")) return "create";
        if (Starts("Delete", "Remove")) return "delete";
        return Starts("Export", "Download") ? "export" : "update";
    }
}
