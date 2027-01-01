using Coolzo.Application.Common.Interfaces;
using Coolzo.Application.Common.Security;
using Coolzo.Contracts.Responses.Auth;
using Coolzo.Domain.Entities;
using Coolzo.Domain.Enums;
using Coolzo.Shared.Constants;
using Coolzo.Shared.Exceptions;
using Coolzo.Shared.Models;
using MediatR;

namespace Coolzo.Application.Features.Auth.Commands.ChangeStaffPassword;

using DomainUser = Coolzo.Domain.Entities.User;

public sealed class ChangeStaffPasswordCommandHandler : IRequestHandler<ChangeStaffPasswordCommand, AuthActionResponse>
{
    private readonly IAuditLogRepository _auditLogRepository;
    private readonly ICurrentDateTime _currentDateTime;
    private readonly ICurrentUserContext _currentUserContext;
    private readonly LoginAttemptGuard _loginAttemptGuard;
    private readonly IPasswordHasher _passwordHasher;
    private readonly IRefreshTokenRepository _refreshTokenRepository;
    private readonly IUnitOfWork _unitOfWork;
    private readonly IUserRepository _userRepository;

    public ChangeStaffPasswordCommandHandler(
        IUserRepository userRepository,
        IPasswordHasher passwordHasher,
        IRefreshTokenRepository refreshTokenRepository,
        IAuditLogRepository auditLogRepository,
        LoginAttemptGuard loginAttemptGuard,
        IUnitOfWork unitOfWork,
        ICurrentDateTime currentDateTime,
        ICurrentUserContext currentUserContext)
    {
        _userRepository = userRepository;
        _passwordHasher = passwordHasher;
        _refreshTokenRepository = refreshTokenRepository;
        _auditLogRepository = auditLogRepository;
        _loginAttemptGuard = loginAttemptGuard;
        _unitOfWork = unitOfWork;
        _currentDateTime = currentDateTime;
        _currentUserContext = currentUserContext;
    }

    public async Task<AuthActionResponse> Handle(ChangeStaffPasswordCommand request, CancellationToken cancellationToken)
    {
        var user = (_currentUserContext.UserId.HasValue
            ? await _userRepository.GetByIdAsync(_currentUserContext.UserId.Value, cancellationToken)
            : null)
            ?? throw new AppException(ErrorCodes.Unauthorized, "Please sign in again.", 401);

        VerifyCurrentPassword(user, request.CurrentPassword);
        var now = _currentDateTime.UtcNow;
        ApplyNewPassword(user, request.NewPassword, now);

        // Every sign-in that used the old password has to sign in again.
        await _refreshTokenRepository.RevokeActiveByUserIdAsync(user.UserId, now, user.UserName, cancellationToken);
        await _auditLogRepository.AddAsync(
            new AuditLog
            {
                UserId = user.UserId,
                ActionName = "StaffChangePassword",
                EntityName = "User",
                EntityId = user.UserId.ToString(),
                TraceId = _currentUserContext.TraceId,
                StatusName = "Success",
                CreatedBy = user.UserName,
                DateCreated = now,
                IPAddress = _currentUserContext.IPAddress
            },
            cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return new AuthActionResponse(true, "Password changed successfully.");
    }

    private void VerifyCurrentPassword(DomainUser user, string currentPassword)
    {
        _loginAttemptGuard.EnsureAllowed(user.UserName);

        // 400 and not 401: a 401 would end the session in the apps.
        if (!_passwordHasher.VerifyPassword(user.PasswordHash, currentPassword))
        {
            _loginAttemptGuard.RecordFailure(user.UserName);
            throw new AppException(ErrorCodes.InvalidCredentials, "The current password is incorrect.", 400);
        }

        _loginAttemptGuard.Reset(user.UserName);
    }

    private void ApplyNewPassword(DomainUser user, string newPassword, DateTime now)
    {
        user.PasswordHash = _passwordHasher.HashPassword(newPassword);
        user.PasswordStorageMode = CustomerPasswordMode.Hashed;
        user.MustChangePassword = false;
        user.IsTemporaryPassword = false;
        user.PasswordLastChangedOnUtc = now;
        user.PasswordUpdatedBy = user.UserName;
        user.LastUpdated = now;
        user.UpdatedBy = user.UserName;
    }
}
