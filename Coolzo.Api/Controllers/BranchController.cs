using Coolzo.Shared.Exceptions;
using System.Text.RegularExpressions;
using System.Text.Json;
using Coolzo.Application.Common.Interfaces;
using Coolzo.Contracts.Common;
using Coolzo.Contracts.Requests.Branch;
using Coolzo.Contracts.Responses.Branch;
using Coolzo.Domain.Entities;
using Coolzo.Domain.Enums;
using Coolzo.Persistence.Context;
using Coolzo.Shared.Constants;
using Coolzo.Shared.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Coolzo.Api.Controllers;

[Authorize]
[Route("api/branches")]
public sealed class BranchController : ApiControllerBase
{
    private const string BranchMasterType = "Branch";
    // a 6-digit PIN code, or a name holding at least one letter
    private static readonly Regex BranchZonePattern = new(@"^(\d{6}|(?=.*[A-Za-z])[A-Za-z0-9 .\-/&()]{2,64})$");

    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web)
    {
        PropertyNameCaseInsensitive = true
    };

    private readonly IAdminConfigurationRepository _adminConfigurationRepository;
    private readonly CoolzoDbContext _dbContext;
    private readonly ICurrentDateTime _currentDateTime;
    private readonly ICurrentUserContext _currentUserContext;
    private readonly IUnitOfWork _unitOfWork;

    public BranchController(
        IAdminConfigurationRepository adminConfigurationRepository,
        CoolzoDbContext dbContext,
        IUnitOfWork unitOfWork,
        ICurrentDateTime currentDateTime,
        ICurrentUserContext currentUserContext)
    {
        _adminConfigurationRepository = adminConfigurationRepository;
        _dbContext = dbContext;
        _unitOfWork = unitOfWork;
        _currentDateTime = currentDateTime;
        _currentUserContext = currentUserContext;
    }

    [HttpGet]
    [Authorize(Policy = PermissionNames.UserRead)]
    [ProducesResponseType(typeof(ApiResponse<IReadOnlyCollection<BranchResponse>>), StatusCodes.Status200OK)]
    public async Task<ActionResult<ApiResponse<IReadOnlyCollection<BranchResponse>>>> GetAsync(
        [FromQuery] string? searchTerm = null,
        [FromQuery] bool? isActive = null,
        CancellationToken cancellationToken = default)
    {
        var records = await _adminConfigurationRepository.SearchDynamicMasterRecordsAsync(
            BranchMasterType,
            searchTerm,
            isActive,
            cancellationToken);
        // One record at a time: a database context cannot run two queries at once.
        var response = new List<BranchResponse>();

        foreach (var record in records)
        {
            response.Add(await MapAsync(record, cancellationToken));
        }

        return Success((IReadOnlyCollection<BranchResponse>)response);
    }

    [HttpGet("{branchId:int}")]
    [Authorize(Policy = PermissionNames.UserRead)]
    [ProducesResponseType(typeof(ApiResponse<BranchResponse>), StatusCodes.Status200OK)]
    public async Task<ActionResult<ApiResponse<BranchResponse>>> GetByIdAsync(
        [FromRoute] int branchId,
        CancellationToken cancellationToken)
    {
        var record = await _adminConfigurationRepository.GetDynamicMasterRecordByIdAsync(branchId, cancellationToken);

        if (record is null || !record.MasterType.Equals(BranchMasterType, StringComparison.OrdinalIgnoreCase) || record.IsDeleted)
        {
            return NotFound();
        }

        return Success(await MapAsync(record, cancellationToken));
    }

    [HttpPost]
    [Authorize(Policy = PermissionNames.UserCreate)]
    [ProducesResponseType(typeof(ApiResponse<BranchResponse>), StatusCodes.Status200OK)]
    public async Task<ActionResult<ApiResponse<BranchResponse>>> CreateAsync(
        [FromBody] BranchUpsertRequest request,
        CancellationToken cancellationToken)
    {
        await ValidateAsync(request, null, cancellationToken);

        var branch = new DynamicMasterRecord
        {
            MasterType = BranchMasterType,
            MasterCode = GenerateMasterCode(request.Name),
            MasterLabel = request.Name.Trim(),
            MasterValue = await BuildPayloadAsync(request, cancellationToken),
            Description = request.Address.Trim(),
            IsActive = request.IsActive,
            IsPublished = true,
            SortOrder = 0,
            CreatedBy = ResolveActorName(),
            DateCreated = _currentDateTime.UtcNow,
            IPAddress = ResolveIpAddress()
        };

        await _adminConfigurationRepository.AddDynamicMasterRecordAsync(branch, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return Success(await MapAsync(branch, cancellationToken), "Branch created successfully.");
    }

    [HttpPut("{branchId:int}")]
    [Authorize(Policy = PermissionNames.UserUpdate)]
    [ProducesResponseType(typeof(ApiResponse<BranchResponse>), StatusCodes.Status200OK)]
    public async Task<ActionResult<ApiResponse<BranchResponse>>> UpdateAsync(
        [FromRoute] int branchId,
        [FromBody] BranchUpsertRequest request,
        CancellationToken cancellationToken)
    {
        var branch = await _adminConfigurationRepository.GetDynamicMasterRecordByIdAsync(branchId, cancellationToken);

        if (branch is null || !branch.MasterType.Equals(BranchMasterType, StringComparison.OrdinalIgnoreCase) || branch.IsDeleted)
        {
            return NotFound();
        }

        await ValidateAsync(request, branch.DynamicMasterRecordId, cancellationToken);

        branch.MasterLabel = request.Name.Trim();
        branch.MasterValue = await BuildPayloadAsync(request, cancellationToken);
        branch.Description = request.Address.Trim();
        branch.IsActive = request.IsActive;
        branch.LastUpdated = _currentDateTime.UtcNow;
        branch.UpdatedBy = ResolveActorName();
        branch.IPAddress = ResolveIpAddress();

        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return Success(await MapAsync(branch, cancellationToken), "Branch updated successfully.");
    }

    private async Task ValidateAsync(BranchUpsertRequest request, long? branchId, CancellationToken cancellationToken)
    {
        var name = request.Name?.Trim() ?? string.Empty;
        var city = request.City?.Trim() ?? string.Empty;
        var address = request.Address?.Trim() ?? string.Empty;
        var zones = NormalizeZones(request.Zones);
        var problem =
            name.Length == 0 || name.Length > 100 ? "Enter a branch name of up to 100 characters."
            : city.Length == 0 || city.Length > 64 ? "Enter a city of up to 64 characters."
            : address.Length == 0 || address.Length > 250 ? "Enter an address of up to 250 characters."
            : zones.Any(zone => !BranchZonePattern.IsMatch(zone)) ? "Each service zone must be a zone name or a 6-digit PIN code."
            : string.Join(",", zones).Length > 100 ? "The service zones are too long. Enter 100 characters or fewer."
            : null;

        if (problem is not null)
        {
            throw new AppException(ErrorCodes.ValidationFailure, problem, 400);
        }

        var branches = await _adminConfigurationRepository.SearchDynamicMasterRecordsAsync(
            BranchMasterType,
            null,
            null,
            cancellationToken);

        if (branches.Any(existing => existing.DynamicMasterRecordId != branchId &&
            existing.MasterLabel.Equals(name, StringComparison.OrdinalIgnoreCase)))
        {
            throw new AppException(ErrorCodes.DuplicateValue, "A branch with this name already exists.", 409);
        }
    }

    private async Task<BranchResponse> MapAsync(DynamicMasterRecord record, CancellationToken cancellationToken)
    {
        var payload = ParsePayload(record.MasterValue);
        var branchId = checked((int)record.DynamicMasterRecordId);
        var managerName = payload.ManagerName;

        if (payload.ManagerId.HasValue)
        {
            managerName = await _dbContext.Users
                .AsNoTracking()
                .Where(user => !user.IsDeleted && user.UserId == payload.ManagerId.Value)
                .Select(user => user.FullName)
                .FirstOrDefaultAsync(cancellationToken) ?? managerName;
        }

        // Users have no branch column, so the count comes from the technician records.
        var technicianCount = await _dbContext.Technicians
            .AsNoTracking()
            .CountAsync(technician =>
                !technician.IsDeleted &&
                technician.IsActive &&
                technician.BranchId == branchId,
                cancellationToken);
        var serviceRequestCount = await _dbContext.ServiceRequests
            .AsNoTracking()
            .CountAsync(serviceRequest =>
                !serviceRequest.IsDeleted &&
                serviceRequest.BranchId == branchId &&
                serviceRequest.CurrentStatus != ServiceRequestStatus.Cancelled,
                cancellationToken);

        return new BranchResponse(
            branchId,
            record.MasterLabel,
            payload.City,
            payload.Address,
            payload.ManagerId,
            managerName,
            payload.Zones,
            record.IsActive,
            technicianCount,
            serviceRequestCount);
    }

    private async Task<string> BuildPayloadAsync(BranchUpsertRequest request, CancellationToken cancellationToken)
    {
        string? managerName = null;

        if (request.ManagerId.HasValue)
        {
            managerName = await _dbContext.Users
                .AsNoTracking()
                .Where(user => !user.IsDeleted && user.UserId == request.ManagerId.Value)
                .Select(user => user.FullName)
                .FirstOrDefaultAsync(cancellationToken);
        }

        return JsonSerializer.Serialize(
            new BranchPayload(
                request.City.Trim(),
                request.Address.Trim(),
                request.ManagerId,
                managerName,
                NormalizeZones(request.Zones)),
            JsonOptions);
    }

    private static BranchPayload ParsePayload(string rawPayload)
    {
        if (string.IsNullOrWhiteSpace(rawPayload))
        {
            return new BranchPayload(string.Empty, string.Empty, null, null, []);
        }

        return JsonSerializer.Deserialize<BranchPayload>(rawPayload, JsonOptions) ??
            new BranchPayload(string.Empty, string.Empty, null, null, []);
    }

    private static string GenerateMasterCode(string branchName)
    {
        var slug = new string(
            branchName
                .Trim()
                .ToLowerInvariant()
                .Select(character => char.IsLetterOrDigit(character) ? character : '-')
                .ToArray())
            .Trim('-');
        var generatedCode = $"{slug}-{Guid.NewGuid():N}";

        return generatedCode[..Math.Min(64, generatedCode.Length)];
    }

    private static IReadOnlyCollection<string> NormalizeZones(IReadOnlyCollection<string>? zones)
    {
        return (zones ?? [])
            .Select(zone => zone.Trim())
            .Where(zone => !string.IsNullOrWhiteSpace(zone))
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToArray();
    }

    private string ResolveActorName()
    {
        return string.IsNullOrWhiteSpace(_currentUserContext.UserName)
            ? "BranchManagement"
            : _currentUserContext.UserName;
    }

    private string ResolveIpAddress()
    {
        return string.IsNullOrWhiteSpace(_currentUserContext.IPAddress)
            ? "127.0.0.1"
            : _currentUserContext.IPAddress;
    }

    private sealed record BranchPayload(
        string City,
        string Address,
        long? ManagerId,
        string? ManagerName,
        IReadOnlyCollection<string> Zones);
}
