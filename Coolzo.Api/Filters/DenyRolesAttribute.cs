using Coolzo.Application.Common.Interfaces;
using Coolzo.Shared.Constants;
using Coolzo.Shared.Exceptions;
using Microsoft.AspNetCore.Mvc.Filters;

namespace Coolzo.Api.Filters;

// Refuses a user whose every role is in the list, even when a permission would let them in.
[AttributeUsage(AttributeTargets.Method | AttributeTargets.Class)]
public sealed class DenyRolesAttribute : Attribute, IAuthorizationFilter
{
    private readonly string[] _roles;

    public DenyRolesAttribute(params string[] roles) => _roles = roles;

    public static bool IsDenied(IEnumerable<string> userRoles, params string[] denied)
    {
        var roles = userRoles.ToArray();
        return roles.Length > 0 && roles.All(denied.Contains);
    }

    public void OnAuthorization(AuthorizationFilterContext context)
    {
        var user = context.HttpContext.RequestServices.GetRequiredService<ICurrentUserContext>();

        if (IsDenied(user.Roles, _roles))
        {
            throw new AppException(ErrorCodes.Forbidden, "Your role cannot open this.", 403);
        }
    }
}
