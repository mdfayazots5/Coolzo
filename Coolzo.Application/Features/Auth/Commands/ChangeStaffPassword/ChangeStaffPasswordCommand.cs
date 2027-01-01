using Coolzo.Contracts.Responses.Auth;
using MediatR;

namespace Coolzo.Application.Features.Auth.Commands.ChangeStaffPassword;

public sealed record ChangeStaffPasswordCommand(string CurrentPassword, string NewPassword) : IRequest<AuthActionResponse>;
