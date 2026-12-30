using System.Text.Json;
using System.Text.RegularExpressions;
using Coolzo.Application.Common.Interfaces;
using Coolzo.Shared.Constants;
using Coolzo.Shared.Exceptions;
using Coolzo.Shared.Models;

namespace Coolzo.Application.Features.MasterDataAdmin;

/// <summary>Checks the values a service zone keeps inside its master record.</summary>
internal static class ZoneRecordRules
{
    private static readonly Regex PinCode = new(@"^\d{6}$");

    public static async Task EnsureValidAsync(
        string masterType,
        string masterValue,
        IAdminConfigurationRepository repository,
        CancellationToken cancellationToken)
    {
        if (!masterType.Trim().Equals("zone", StringComparison.OrdinalIgnoreCase) || !masterValue.TrimStart().StartsWith('{'))
        {
            return;
        }

        using var document = JsonDocument.Parse(masterValue);

        if (document.RootElement.TryGetProperty("pinCodes", out var pinCodes) && pinCodes.ValueKind == JsonValueKind.Array &&
            pinCodes.EnumerateArray().Any(item => !PinCode.IsMatch(item.ToString().Trim())))
        {
            throw new AppException(ErrorCodes.ValidationFailure, "Each PIN code must be 6 digits.", 400);
        }

        if (document.RootElement.TryGetProperty("defaultBranchId", out var branch) &&
            !string.IsNullOrWhiteSpace(branch.ToString()))
        {
            var record = long.TryParse(branch.ToString(), out var branchId)
                ? await repository.GetDynamicMasterRecordByIdAsync(branchId, cancellationToken)
                : null;

            if (record is null || record.IsDeleted || !record.MasterType.Equals("branch", StringComparison.OrdinalIgnoreCase))
            {
                throw new AppException(ErrorCodes.ValidationFailure, "The selected branch does not exist.", 400);
            }
        }
    }
}
