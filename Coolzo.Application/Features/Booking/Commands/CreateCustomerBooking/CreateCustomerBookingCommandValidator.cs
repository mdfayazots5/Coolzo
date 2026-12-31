using Coolzo.Domain.Enums;
using FluentValidation;

namespace Coolzo.Application.Features.Booking.Commands.CreateCustomerBooking;

public sealed class CreateCustomerBookingCommandValidator : AbstractValidator<CreateCustomerBookingCommand>
{
    public CreateCustomerBookingCommandValidator()
    {
        RuleFor(request => request.ServiceId).GreaterThan(0);
        RuleFor(request => request.AcTypeId).GreaterThan(0);
        // Tonnage/Brand optional — verified on-site by the technician. Validate only if supplied.
        RuleFor(request => request.TonnageId).GreaterThan(0).When(request => request.TonnageId.HasValue);
        RuleFor(request => request.BrandId).GreaterThan(0).When(request => request.BrandId.HasValue);
        // Slot required for normal bookings; emergency bookings are dispatched without a pre-selected slot.
        RuleFor(request => request.SlotAvailabilityId)
            .NotNull()
            .Must(slotAvailabilityId => slotAvailabilityId > 0)
            .When(request => !request.IsEmergency)
            .WithMessage("A time slot is required for non-emergency bookings.");
        RuleFor(request => request.CustomerName).MaximumLength(128).When(request => !string.IsNullOrWhiteSpace(request.CustomerName));
        RuleFor(request => request.MobileNumber).Matches("^[0-9]{8,16}$").When(request => !string.IsNullOrWhiteSpace(request.MobileNumber));
        RuleFor(request => request.EmailAddress).EmailAddress().When(request => !string.IsNullOrWhiteSpace(request.EmailAddress));
        RuleFor(request => request.EmailAddress).MaximumLength(128);
        RuleFor(request => request.AddressLine1).NotEmpty().MaximumLength(256);
        RuleFor(request => request.AddressLine2).MaximumLength(256);
        RuleFor(request => request.Landmark).MaximumLength(128);
        RuleFor(request => request.CityName).NotEmpty().MaximumLength(128);
        RuleFor(request => request.Pincode).Matches("^[0-9]{4,8}$");
        RuleFor(request => request.AddressLabel).MaximumLength(64);
        RuleFor(request => request.ModelName).MaximumLength(128);
        RuleFor(request => request.IssueNotes).MaximumLength(512);
        RuleFor(request => request.EmergencySurchargeAmount).GreaterThanOrEqualTo(0).When(request => request.EmergencySurchargeAmount.HasValue);
        RuleFor(request => request.IdempotencyKey).MaximumLength(128);
        RuleFor(request => request.Latitude).Must(latitude => latitude is null || (latitude >= -90 && latitude <= 90)).WithMessage("Latitude must be between -90 and 90.");
        RuleFor(request => request.Longitude).Must(longitude => longitude is null || (longitude >= -180 && longitude <= 180)).WithMessage("Longitude must be between -180 and 180.");
        RuleFor(request => request.SourceChannel)
            .NotEmpty()
            .Must(BeValidSourceChannel)
            .WithMessage("Source channel is invalid.");
    }

    private static bool BeValidSourceChannel(string sourceChannel)
    {
        return Enum.TryParse<BookingSourceChannel>(sourceChannel, true, out _);
    }
}
