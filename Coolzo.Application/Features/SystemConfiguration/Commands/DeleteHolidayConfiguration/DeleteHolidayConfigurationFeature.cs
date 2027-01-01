using Coolzo.Application.Common.Interfaces;
using Coolzo.Application.Common.Mappings;
using Coolzo.Application.Common.Services;
using Coolzo.Contracts.Responses.Admin;
using Coolzo.Domain.Entities;
using Coolzo.Shared.Constants;
using Coolzo.Shared.Exceptions;
using Coolzo.Shared.Models;
using FluentValidation;
using MediatR;

namespace Coolzo.Application.Features.SystemConfiguration.Commands.DeleteHolidayConfiguration;

public sealed record DeleteHolidayConfigurationCommand(long HolidayConfigurationId) : IRequest<HolidayConfigurationResponse>;

public sealed class DeleteHolidayConfigurationCommandValidator : AbstractValidator<DeleteHolidayConfigurationCommand>
{
    public DeleteHolidayConfigurationCommandValidator()
    {
        RuleFor(request => request.HolidayConfigurationId).GreaterThan(0);
    }
}

public sealed class DeleteHolidayConfigurationCommandHandler : IRequestHandler<DeleteHolidayConfigurationCommand, HolidayConfigurationResponse>
{
    private readonly AdminActivityLogger _adminActivityLogger;
    private readonly IAdminConfigurationRepository _adminConfigurationRepository;
    private readonly ICurrentDateTime _currentDateTime;
    private readonly ICurrentUserContext _currentUserContext;
    private readonly IAppLogger<DeleteHolidayConfigurationCommandHandler> _logger;
    private readonly IUnitOfWork _unitOfWork;

    public DeleteHolidayConfigurationCommandHandler(
        IAdminConfigurationRepository adminConfigurationRepository,
        IUnitOfWork unitOfWork,
        ICurrentDateTime currentDateTime,
        ICurrentUserContext currentUserContext,
        AdminActivityLogger adminActivityLogger,
        IAppLogger<DeleteHolidayConfigurationCommandHandler> logger)
    {
        _adminConfigurationRepository = adminConfigurationRepository;
        _unitOfWork = unitOfWork;
        _currentDateTime = currentDateTime;
        _currentUserContext = currentUserContext;
        _adminActivityLogger = adminActivityLogger;
        _logger = logger;
    }

    public async Task<HolidayConfigurationResponse> Handle(DeleteHolidayConfigurationCommand request, CancellationToken cancellationToken)
    {
        var entity = await _adminConfigurationRepository.GetHolidayByIdAsync(request.HolidayConfigurationId, cancellationToken)
            ?? throw new AppException(ErrorCodes.NotFound, "The requested holiday could not be found.", 404);

        entity.IsActive = false;
        entity.IsDeleted = true;
        entity.DateDeleted = _currentDateTime.UtcNow;
        entity.DeletedBy = _currentUserContext.UserName;
        entity.UpdatedBy = _currentUserContext.UserName;
        entity.LastUpdated = _currentDateTime.UtcNow;
        entity.IPAddress = _currentUserContext.IPAddress;

        await _adminActivityLogger.WriteAsync(
            "DeleteHolidayConfiguration",
            nameof(HolidayConfiguration),
            entity.HolidayDate.ToString("yyyy-MM-dd"),
            entity.HolidayName,
            cancellationToken);

        await _unitOfWork.SaveChangesAsync(cancellationToken);

        _logger.LogInformation("Holiday {HolidayDate} removed by {UserName}.", entity.HolidayDate, _currentUserContext.UserName);

        return AdminResponseMapper.ToResponse(entity);
    }
}
