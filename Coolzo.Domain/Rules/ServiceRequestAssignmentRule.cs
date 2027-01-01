using Coolzo.Domain.Entities;
using Coolzo.Domain.Enums;

namespace Coolzo.Domain.Rules;

public static class ServiceRequestAssignmentRule
{
    // The assignment row stays active after the job ends (it records who did it), so the request status decides.
    public static bool IsHoldingTechnician(ServiceRequestAssignment assignment)
    {
        return assignment.IsActiveAssignment &&
            !assignment.IsDeleted &&
            assignment.ServiceRequest?.CurrentStatus is not (ServiceRequestStatus.SubmittedForClosure or ServiceRequestStatus.Cancelled);
    }

    public static bool IsBookedWork(ServiceRequestAssignment assignment)
    {
        return assignment.IsActiveAssignment &&
            !assignment.IsDeleted &&
            assignment.ServiceRequest?.CurrentStatus != ServiceRequestStatus.Cancelled;
    }
}
