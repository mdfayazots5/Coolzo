using System.Globalization;
using System.Text.Json;

namespace Coolzo.Application.Features.SystemConfiguration;

public static class ConfigurationValueRules
{
    public const string Message = "The value does not match the value type of this setting.";

    // Types that are not listed here are free text and accepted as they are.
    public static bool Matches(string? value, string? valueType)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return true;
        }

        switch (valueType?.Trim().ToLowerInvariant())
        {
            case "json":
                try
                {
                    using var _ = JsonDocument.Parse(value);
                    return true;
                }
                catch (JsonException)
                {
                    return false;
                }
            case "bool":
            case "boolean":
                return bool.TryParse(value, out _);
            case "int":
            case "integer":
                return long.TryParse(value, NumberStyles.Integer, CultureInfo.InvariantCulture, out _);
            case "number":
            case "decimal":
                return decimal.TryParse(value, NumberStyles.Number, CultureInfo.InvariantCulture, out _);
            default:
                return true;
        }
    }
}
