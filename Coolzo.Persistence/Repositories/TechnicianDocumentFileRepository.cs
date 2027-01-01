using Coolzo.Application.Common.Interfaces;
using Coolzo.Domain.Entities;
using Coolzo.Persistence.Context;
using Microsoft.EntityFrameworkCore;

namespace Coolzo.Persistence.Repositories;

public sealed class TechnicianDocumentFileRepository : ITechnicianDocumentFileRepository
{
    private readonly CoolzoDbContext _dbContext;

    public TechnicianDocumentFileRepository(CoolzoDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public Task<TechnicianDocumentFile?> GetCurrentAsync(long technicianDocumentId, CancellationToken cancellationToken)
    {
        return _dbContext.TechnicianDocumentFiles
            .AsNoTracking()
            .Where(entity => entity.TechnicianDocumentId == technicianDocumentId && !entity.IsDeleted)
            .OrderByDescending(entity => entity.TechnicianDocumentFileId)
            .FirstOrDefaultAsync(cancellationToken);
    }

    public async Task RetireExistingAsync(long technicianDocumentId, string deletedBy, DateTime deletedOnUtc, CancellationToken cancellationToken)
    {
        // Ids only: the old file content is not worth loading to mark it deleted.
        var ids = await _dbContext.TechnicianDocumentFiles
            .Where(entity => entity.TechnicianDocumentId == technicianDocumentId && !entity.IsDeleted)
            .Select(entity => entity.TechnicianDocumentFileId)
            .ToListAsync(cancellationToken);

        foreach (var id in ids)
        {
            var file = new TechnicianDocumentFile { TechnicianDocumentFileId = id };
            _dbContext.TechnicianDocumentFiles.Attach(file);
            file.IsDeleted = true;
            file.DeletedBy = deletedBy;
            file.DateDeleted = deletedOnUtc;
        }
    }

    public Task AddAsync(TechnicianDocumentFile file, CancellationToken cancellationToken)
    {
        return _dbContext.TechnicianDocumentFiles.AddAsync(file, cancellationToken).AsTask();
    }
}
