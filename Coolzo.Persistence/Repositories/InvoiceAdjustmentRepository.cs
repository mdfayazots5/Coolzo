using Coolzo.Application.Common.Interfaces;
using Coolzo.Domain.Entities;
using Coolzo.Persistence.Context;
using Microsoft.EntityFrameworkCore;

namespace Coolzo.Persistence.Repositories;

public sealed class InvoiceAdjustmentRepository : IInvoiceAdjustmentRepository
{
    private readonly CoolzoDbContext _dbContext;

    public InvoiceAdjustmentRepository(CoolzoDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<int> GetLatestVersionNumberAsync(long invoiceHeaderId, CancellationToken cancellationToken)
    {
        return await _dbContext.InvoiceVersions
            .Where(entity => entity.InvoiceHeaderId == invoiceHeaderId)
            .MaxAsync(entity => (int?)entity.VersionNumber, cancellationToken) ?? 0;
    }

    public async Task<IReadOnlyCollection<InvoiceVersion>> GetVersionsAsync(long invoiceHeaderId, CancellationToken cancellationToken)
    {
        return await _dbContext.InvoiceVersions
            .AsNoTracking()
            .Where(entity => entity.InvoiceHeaderId == invoiceHeaderId && !entity.IsDeleted)
            .OrderByDescending(entity => entity.VersionNumber)
            .ToArrayAsync(cancellationToken);
    }

    public Task AddVersionAsync(InvoiceVersion invoiceVersion, CancellationToken cancellationToken)
    {
        return _dbContext.InvoiceVersions.AddAsync(invoiceVersion, cancellationToken).AsTask();
    }

    public Task<bool> CreditNoteNumberExistsAsync(string creditNoteNumber, CancellationToken cancellationToken)
    {
        return _dbContext.CreditNotes.AnyAsync(entity => entity.CreditNoteNumber == creditNoteNumber, cancellationToken);
    }

    public Task AddCreditNoteAsync(CreditNote creditNote, CancellationToken cancellationToken)
    {
        return _dbContext.CreditNotes.AddAsync(creditNote, cancellationToken).AsTask();
    }
}
