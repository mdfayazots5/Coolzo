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

namespace Coolzo.Application.Features.SystemConfiguration.Commands.UpdateHolidayConfiguration;

public sealed record UpdateHolidayConfigurationCommand(
    long HolidayConfigurationId,
    DateOnly HolidayDate,
    string HolidayName,
    bool IsRecurringAnnually,
    bool IsActive) : IRequest<HolidayConfigurationResponse>;

public sealed class UpdateHolidayConfigurationCommandValidator : AbstractValidator<UpdateHolidayConfigurationCommand>
{
    public UpdateHolidayConfigurationCommandValidator()
    {
        RuleFor(request => request.HolidayConfigurationId).GreaterThan(0);
        RuleFor(request => request.HolidayName).NotEmpty().MaximumLength(128);
    }
}

public sealed class UpdateHolidayConfigurationCommandHandler : IRequestHandler<UpdateHolidayConfigurationCommand, HolidayConfigurationResponse>
{
    private readonly AdminActivityLogger _adminActivityLogger;
    private readonly IAdminConfigurationRepository _adminConfigurationRepository;
    private readonly ICurrentDateTime _currentDateTime;
    private readonly ICurrentUserContext _currentUserContext;
    private readonly IAppLogger<UpdateHolidayConfigurationCommandHandler> _logger;
    private readonly IUnitOfWork _unitOfWork;

    public UpdateHolidayConfigurationCommandHandler(
        IAdminConfigurationRepository adminConfigurationRepository,
        IUnitOfWork unitOfWork,
        ICurrentDateTime currentDateTime,
        ICurrentUserContext currentUserContext,
        AdminActivityLogger adminActivityLogger,
        IAppLogger<UpdateHolidayConfigurationCommandHandler> logger)
    {
        _adminConfigurationRepository = adminConfigurationRepository;
        _unitOfWork = unitOfWork;
        _currentDateTime = currentDateTime;
        _currentUserContext = currentUserContext;
        _adminActivityLogger = adminActivityLogger;
        _logger = logger;
    }

    public async Task<HolidayConfigurationResponse> Handle(UpdateHolidayConfigurationCommand request, CancellationToken cancellationToken)
    {
        var entity = await _adminConfigurationRepository.GetHolidayByIdAsync(request.HolidayConfigurationId, cancellationToken)
            ?? throw new AppException(ErrorCodes.NotFound, "The requested holiday could not be found.", 404);

        var duplicate = await _adminConfigurationRepository.GetHolidayByDateAsync(request.HolidayDate, entity.HolidayConfigurationId, cancellationToken);

        if (duplicate is not null)
        {
            throw new AppException(ErrorCodes.DuplicateValue, "A holiday already exists for the requested date.", 409);
        }

        // the date is unique in the database, removed holidays included
        if (await _adminConfigurationRepository.GetRemovedHolidayByDateAsync(request.HolidayDate, cancellationToken) is not null)
        {
            throw new AppException(ErrorCodes.DuplicateValue, "A removed holiday used this date. Add it as a new holiday instead.", 409);
        }

        entity.HolidayDate = request.HolidayDate;
        entity.HolidayName = request.HolidayName.Trim();
        entity.IsRecurringAnnually = request.IsRecurringAnnually;
        entity.IsActive = request.IsActive;
        entity.UpdatedBy = _currentUserContext.UserName;
        entity.LastUpdated = _currentDateTime.UtcNow;
        entity.IPAddress = _currentUserContext.IPAddress;

        await _adminActivityLogger.WriteAsync(
            "UpdateHolidayConfiguration",
            nameof(HolidayConfiguration),
            entity.HolidayDate.ToString("yyyy-MM-dd"),
            entity.HolidayName,
            cancellationToken);

        await _unitOfWork.SaveChangesAsync(cancellationToken);

        _logger.LogInformation("Holiday {HolidayDate} updated by {UserName}.", entity.HolidayDate, _currentUserContext.UserName);

        return AdminResponseMapper.ToResponse(entity);
    }
}
