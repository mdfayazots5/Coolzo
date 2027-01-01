using Coolzo.Domain.Entities;

namespace Coolzo.Application.Common.Interfaces;

public interface ITechnicianDocumentFileRepository
{
    Task<TechnicianDocumentFile?> GetCurrentAsync(long technicianDocumentId, CancellationToken cancellationToken);

    Task RetireExistingAsync(long technicianDocumentId, string deletedBy, DateTime deletedOnUtc, CancellationToken cancellationToken);

    Task AddAsync(TechnicianDocumentFile file, CancellationToken cancellationToken);
}
