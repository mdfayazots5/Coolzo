using Coolzo.Application.Common.Interfaces;
using Coolzo.Application.Common.Models;
using Coolzo.Contracts.Responses.Billing;
using Coolzo.Domain.Entities;
using Coolzo.Domain.Enums;
using Coolzo.Shared.Constants;
using Coolzo.Shared.Exceptions;
using Coolzo.Shared.Models;
using MediatR;

namespace Coolzo.Application.Features.Billing.Adjustments;

public sealed class EditInvoiceCommandHandler : IRequestHandler<EditInvoiceCommand, InvoiceDetailResponse>
{
    private readonly InvoiceAdjustmentService _adjustmentService;
    private readonly IBillingCalculationService _billingCalculationService;
    private readonly ICurrentDateTime _currentDateTime;
    private readonly ICurrentUserContext _currentUserContext;
    private readonly IUnitOfWork _unitOfWork;

    public EditInvoiceCommandHandler(
        InvoiceAdjustmentService adjustmentService,
        IBillingCalculationService billingCalculationService,
        IUnitOfWork unitOfWork,
        ICurrentDateTime currentDateTime,
        ICurrentUserContext currentUserContext)
    {
        _adjustmentService = adjustmentService;
        _billingCalculationService = billingCalculationService;
        _unitOfWork = unitOfWork;
        _currentDateTime = currentDateTime;
        _currentUserContext = currentUserContext;
    }

    public async Task<InvoiceDetailResponse> Handle(EditInvoiceCommand request, CancellationToken cancellationToken)
    {
        var invoice = await _adjustmentService.LoadAsync(request.InvoiceId, cancellationToken);
        InvoiceAdjustmentService.EnsureChangeable(invoice);

        var result = _adjustmentService.Calculate(
            invoice,
            request.Lines.Select(line => new BillingLineCalculationInput(line.Quantity, line.UnitPrice)).ToArray(),
            invoice.DiscountAmount);
        var snapshot = InvoiceAdjustmentService.Snapshot(invoice);
        var now = _currentDateTime.UtcNow;

        foreach (var line in invoice.Lines.Where(line => !line.IsDeleted).ToArray())
        {
            line.IsDeleted = true;
            line.DeletedBy = _currentUserContext.UserName;
            line.DateDeleted = now;
        }

        foreach (var line in request.Lines)
        {
            invoice.Lines.Add(new InvoiceLine
            {
                LineType = Enum.Parse<QuotationLineType>(line.LineType, true),
                LineDescription = line.LineDescription.Trim(),
                Quantity = line.Quantity,
                UnitPrice = line.UnitPrice,
                LineAmount = _billingCalculationService.CalculateLineAmount(line.Quantity, line.UnitPrice),
                BranchId = invoice.BranchId,
                CreatedBy = _currentUserContext.UserName,
                DateCreated = now,
                IPAddress = _currentUserContext.IPAddress
            });
        }

        await _adjustmentService.ApplyAsync(invoice, result, InvoiceChangeType.Edit, request.Reason.Trim(), snapshot, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return BillingResponseMapper.ToInvoiceDetail(invoice);
    }
}

public sealed class ApplyInvoiceDiscountCommandHandler : IRequestHandler<ApplyInvoiceDiscountCommand, InvoiceDetailResponse>
{
    private readonly InvoiceAdjustmentService _adjustmentService;
    private readonly IUnitOfWork _unitOfWork;

    public ApplyInvoiceDiscountCommandHandler(InvoiceAdjustmentService adjustmentService, IUnitOfWork unitOfWork)
    {
        _adjustmentService = adjustmentService;
        _unitOfWork = unitOfWork;
    }

    public async Task<InvoiceDetailResponse> Handle(ApplyInvoiceDiscountCommand request, CancellationToken cancellationToken)
    {
        var invoice = await _adjustmentService.LoadAsync(request.InvoiceId, cancellationToken);
        InvoiceAdjustmentService.EnsureChangeable(invoice);

        if (request.Amount == invoice.DiscountAmount)
        {
            throw new AppException(ErrorCodes.ValidationFailure, "The invoice already has this discount.", 409);
        }

        var lines = invoice.Lines
            .Where(line => !line.IsDeleted)
            .Select(line => new BillingLineCalculationInput(line.Quantity, line.UnitPrice))
            .ToArray();
        var result = _adjustmentService.Calculate(invoice, lines, request.Amount);
        var snapshot = InvoiceAdjustmentService.Snapshot(invoice);

        await _adjustmentService.ApplyAsync(invoice, result, InvoiceChangeType.Discount, request.Reason.Trim(), snapshot, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return BillingResponseMapper.ToInvoiceDetail(invoice);
    }
}

public sealed class IssueCreditNoteCommandHandler : IRequestHandler<IssueCreditNoteCommand, InvoiceDetailResponse>
{
    private readonly IInvoiceAdjustmentRepository _adjustmentRepository;
    private readonly InvoiceAdjustmentService _adjustmentService;
    private readonly ICurrentDateTime _currentDateTime;
    private readonly ICurrentUserContext _currentUserContext;
    private readonly IUnitOfWork _unitOfWork;

    public IssueCreditNoteCommandHandler(
        InvoiceAdjustmentService adjustmentService,
        IInvoiceAdjustmentRepository adjustmentRepository,
        IUnitOfWork unitOfWork,
        ICurrentDateTime currentDateTime,
        ICurrentUserContext currentUserContext)
    {
        _adjustmentService = adjustmentService;
        _adjustmentRepository = adjustmentRepository;
        _unitOfWork = unitOfWork;
        _currentDateTime = currentDateTime;
        _currentUserContext = currentUserContext;
    }

    public async Task<InvoiceDetailResponse> Handle(IssueCreditNoteCommand request, CancellationToken cancellationToken)
    {
        var invoice = await _adjustmentService.LoadAsync(request.InvoiceId, cancellationToken);
        var earlier = invoice.CreditNotes.Where(note => !note.IsDeleted).ToArray();
        var remaining = invoice.SubTotalAmount - invoice.DiscountAmount - earlier.Sum(note => note.TaxableAmount);
        var amount = Math.Round(request.Amount, 2, MidpointRounding.AwayFromZero);

        if (amount <= 0 || amount > remaining)
        {
            throw new AppException(ErrorCodes.ValidationFailure, $"A credit note can be at most {Math.Max(0, remaining):0.00} before GST.", 409);
        }

        // Crediting all that is left takes all the GST that is left, so rounding cannot strand a paisa.
        var tax = amount == remaining
            ? invoice.TaxAmount - earlier.Sum(note => note.TaxAmount)
            : Math.Round(amount * invoice.TaxPercentage / 100m, 2, MidpointRounding.AwayFromZero);
        var now = _currentDateTime.UtcNow;
        var creditNote = new CreditNote
        {
            CreditNoteNumber = await GenerateNumberAsync(now, cancellationToken),
            InvoiceHeaderId = invoice.InvoiceHeaderId,
            TaxableAmount = amount,
            TaxAmount = tax,
            TotalAmount = amount + tax,
            Reason = request.Reason.Trim(),
            IssuedByUserId = _currentUserContext.UserId,
            IssuedOnUtc = now,
            BranchId = invoice.BranchId,
            CreatedBy = _currentUserContext.UserName,
            DateCreated = now,
            IPAddress = _currentUserContext.IPAddress
        };
        var previousBalance = invoice.BalanceAmount;

        invoice.CreditNotes.Add(creditNote);
        await _adjustmentRepository.AddCreditNoteAsync(creditNote, cancellationToken);

        var credited = earlier.Sum(note => note.TotalAmount) + creditNote.TotalAmount;
        invoice.BalanceAmount = Math.Max(0, invoice.GrandTotalAmount - invoice.PaidAmount - credited);

        if (invoice.BalanceAmount == 0)
        {
            invoice.CurrentStatus = InvoicePaymentStatus.Paid;
        }

        await _adjustmentService.RecordAsync(
            invoice,
            $"Credit note {creditNote.CreditNoteNumber} for {creditNote.TotalAmount:0.00}: {creditNote.Reason}",
            "IssueCreditNote",
            previousBalance.ToString("0.00"),
            invoice.BalanceAmount.ToString("0.00"),
            cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return BillingResponseMapper.ToInvoiceDetail(invoice);
    }

    private async Task<string> GenerateNumberAsync(DateTime now, CancellationToken cancellationToken)
    {
        while (true)
        {
            var number = $"CN-{now:yyyyMMdd}-{Random.Shared.Next(0, 1000000):D6}";

            if (!await _adjustmentRepository.CreditNoteNumberExistsAsync(number, cancellationToken))
            {
                return number;
            }
        }
    }
}
