using Coolzo.Domain.Entities;

namespace Coolzo.Application.Common.Interfaces;

public interface IInvoiceAdjustmentRepository
{
    Task<int> GetLatestVersionNumberAsync(long invoiceHeaderId, CancellationToken cancellationToken);

    Task<IReadOnlyCollection<InvoiceVersion>> GetVersionsAsync(long invoiceHeaderId, CancellationToken cancellationToken);

    Task AddVersionAsync(InvoiceVersion invoiceVersion, CancellationToken cancellationToken);

    Task<bool> CreditNoteNumberExistsAsync(string creditNoteNumber, CancellationToken cancellationToken);

    Task AddCreditNoteAsync(CreditNote creditNote, CancellationToken cancellationToken);
}
