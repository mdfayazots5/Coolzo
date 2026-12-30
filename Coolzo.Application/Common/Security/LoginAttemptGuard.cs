using Coolzo.Shared.Constants;
using Coolzo.Shared.Exceptions;
using Microsoft.Extensions.Caching.Memory;

namespace Coolzo.Application.Common.Security;

/// <summary>
/// Slows down password, PIN and code guessing: after five wrong attempts a sign-in name is refused
/// for fifteen minutes. Counts are held in memory, so each API instance counts its own.
/// </summary>
public sealed class LoginAttemptGuard
{
    private const int MaximumFailures = 5;
    private static readonly TimeSpan LockPeriod = TimeSpan.FromMinutes(15);

    private readonly IMemoryCache _cache;

    public LoginAttemptGuard(IMemoryCache cache)
    {
        _cache = cache;
    }

    public void EnsureAllowed(string loginId)
    {
        if (_cache.TryGetValue(Key(loginId), out int failures) && failures >= MaximumFailures)
        {
            throw new AppException(
                ErrorCodes.TooManyAttempts,
                "Too many wrong attempts. Please try again in 15 minutes.",
                429);
        }
    }

    public void RecordFailure(string loginId)
    {
        var key = Key(loginId);
        _cache.TryGetValue(key, out int failures);
        _cache.Set(key, failures + 1, LockPeriod);
    }

    public void Reset(string loginId)
    {
        _cache.Remove(Key(loginId));
    }

    private static string Key(string loginId) => $"login-failures:{loginId.Trim().ToLowerInvariant()}";
}
