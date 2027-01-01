using System.Text.Json;
using Coolzo.Application.Common.Interfaces;
using Coolzo.Application.Common.Models;
using Coolzo.Domain.Entities;
using Coolzo.Domain.Enums;
using Coolzo.Shared.Constants;
using Coolzo.Shared.Exceptions;
using Coolzo.Shared.Models;

namespace Coolzo.Application.Features.Billing.Adjustments;

/// <summary>Rules shared by invoice edit, discount and credit note.</summary>
public sealed class InvoiceAdjustmentService
{
    private readonly IInvoiceAdjustmentRepository _adjustmentRepository;
    private readonly IAuditLogRepository _auditLogRepository;
    private readonly BillingAccessService _billingAccessService;
    private readonly IBillingCalculationService _billingCalculationService;
    private readonly IBillingRepository _billingRepository;
    private readonly ICurrentDateTime _currentDateTime;
    private readonly ICurrentUserContext _currentUserContext;

    public InvoiceAdjustmentService(
        IBillingRepository billingRepository,
        IInvoiceAdjustmentRepository adjustmentRepository,
        IBillingCalculationService billingCalculationService,
        BillingAccessService billingAccessService,
        IAuditLogRepository auditLogRepository,
        ICurrentDateTime currentDateTime,
        ICurrentUserContext currentUserContext)
    {
        _billingRepository = billingRepository;
        _adjustmentRepository = adjustmentRepository;
        _billingCalculationService = billingCalculationService;
        _billingAccessService = billingAccessService;
        _auditLogRepository = auditLogRepository;
        _currentDateTime = currentDateTime;
        _currentUserContext = currentUserContext;
    }

    public async Task<InvoiceHeader> LoadAsync(long invoiceId, CancellationToken cancellationToken)
    {
        _billingAccessService.EnsureMoneyAdjustmentAccess();

        return await _billingRepository.GetInvoiceByIdForUpdateAsync(invoiceId, cancellationToken)
            ?? throw new AppException(ErrorCodes.NotFound, "The requested invoice could not be found.", 404);
    }

    public static void EnsureChangeable(InvoiceHeader invoice)
    {
        if (invoice.CurrentStatus == InvoicePaymentStatus.Paid)
        {
            throw new AppException(ErrorCodes.ValidationFailure, "A paid invoice cannot be edited or discounted.", 409);
        }

        if (invoice.CreditNotes.Any(note => !note.IsDeleted))
        {
            throw new AppException(ErrorCodes.ValidationFailure, "This invoice has a credit note, so it can no longer be edited or discounted.", 409);
        }
    }

    public BillingCalculationResult Calculate(InvoiceHeader invoice, IReadOnlyCollection<BillingLineCalculationInput> lines, decimal discountAmount)
    {
        var result = _billingCalculationService.CalculateInvoice(lines, discountAmount, invoice.TaxPercentage, invoice.PaidAmount);

        if (result.DiscountAmount > result.SubTotalAmount)
        {
            throw new AppException(ErrorCodes.ValidationFailure, "The discount cannot be more than the subtotal.", 400);
        }

        if (result.GrandTotalAmount < invoice.PaidAmount)
        {
            throw new AppException(ErrorCodes.ValidationFailure, "The new total would be less than the amount already paid.", 409);
        }

        return result;
    }

    public static string Snapshot(InvoiceHeader invoice)
    {
        return JsonSerializer.Serialize(new
        {
            invoice.SubTotalAmount,
            invoice.DiscountAmount,
            invoice.TaxPercentage,
            invoice.TaxAmount,
            invoice.GrandTotalAmount,
            Lines = invoice.Lines
                .Where(line => !line.IsDeleted)
                .OrderBy(line => line.InvoiceLineId)
                .Select(line => new { LineType = line.LineType.ToString(), line.LineDescription, line.Quantity, line.UnitPrice, line.LineAmount })
        });
    }

    public async Task ApplyAsync(
        InvoiceHeader invoice,
        BillingCalculationResult result,
        InvoiceChangeType changeType,
        string reason,
        string previousSnapshot,
        CancellationToken cancellationToken)
    {
        var previousTotal = invoice.GrandTotalAmount;
        var now = _currentDateTime.UtcNow;

        await _adjustmentRepository.AddVersionAsync(
            new InvoiceVersion
            {
                InvoiceHeaderId = invoice.InvoiceHeaderId,
                VersionNumber = await _adjustmentRepository.GetLatestVersionNumberAsync(invoice.InvoiceHeaderId, cancellationToken) + 1,
                ChangeType = changeType,
                Reason = reason,
                PreviousGrandTotalAmount = previousTotal,
                NewGrandTotalAmount = result.GrandTotalAmount,
                SnapshotJson = previousSnapshot,
                ChangedByUserId = _currentUserContext.UserId,
                ChangedOnUtc = now,
                BranchId = invoice.BranchId,
                CreatedBy = _currentUserContext.UserName,
                DateCreated = now,
                IPAddress = _currentUserContext.IPAddress
            },
            cancellationToken);

        invoice.SubTotalAmount = result.SubTotalAmount;
        invoice.DiscountAmount = result.DiscountAmount;
        invoice.TaxAmount = result.TaxAmount;
        invoice.GrandTotalAmount = result.GrandTotalAmount;
        invoice.BalanceAmount = result.BalanceAmount;
        invoice.CurrentStatus = result.InvoicePaymentStatus;

        var isDiscount = changeType == InvoiceChangeType.Discount;
        await RecordAsync(
            invoice,
            $"{(isDiscount ? "Discount applied" : "Invoice edited")}: {reason}",
            isDiscount ? "ApplyInvoiceDiscount" : "EditInvoice",
            previousTotal.ToString("0.00"),
            result.GrandTotalAmount.ToString("0.00"),
            cancellationToken);
    }

    // Billing history entry, audit entry and the updated stamp. The caller saves.
    public async Task RecordAsync(
        InvoiceHeader invoice,
        string historyRemarks,
        string auditAction,
        string oldValue,
        string newValue,
        CancellationToken cancellationToken)
    {
        var now = _currentDateTime.UtcNow;

        invoice.UpdatedBy = _currentUserContext.UserName;
        invoice.LastUpdated = now;
        invoice.BillingStatusHistories.Add(new BillingStatusHistory
        {
            QuotationHeaderId = invoice.QuotationHeaderId,
            EntityType = BillingEntityType.Invoice,
            StatusName = invoice.CurrentStatus.ToString(),
            Remarks = historyRemarks,
            StatusDateUtc = now,
            CreatedBy = _currentUserContext.UserName,
            DateCreated = now,
            IPAddress = _currentUserContext.IPAddress
        });

        await _auditLogRepository.AddAsync(
            new AuditLog
            {
                UserId = _currentUserContext.UserId,
                ActionName = auditAction,
                EntityName = nameof(InvoiceHeader),
                EntityId = invoice.InvoiceNumber,
                TraceId = _currentUserContext.TraceId,
                StatusName = "Success",
                OldValues = oldValue,
                NewValues = newValue,
                CreatedBy = _currentUserContext.UserName,
                DateCreated = now,
                IPAddress = _currentUserContext.IPAddress
            },
            cancellationToken);
    }
}
