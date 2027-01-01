using Coolzo.Application.Common.Interfaces;
using Coolzo.Application.Common.Models;
using Coolzo.Contracts.Responses.Billing;
using Coolzo.Domain.Entities;
using Coolzo.Domain.Enums;
using Coolzo.Shared.Constants;
using Coolzo.Shared.Exceptions;
using Coolzo.Shared.Models;
using MediatR;

namespace Coolzo.Application.Features.Billing.Commands.CreateManualInvoice;

public sealed class CreateManualInvoiceCommandHandler : IRequestHandler<CreateManualInvoiceCommand, InvoiceDetailResponse>
{
    private readonly IAuditLogRepository _auditLogRepository;
    private readonly BillingAccessService _billingAccessService;
    private readonly IBillingCalculationService _billingCalculationService;
    private readonly IBillingRepository _billingRepository;
    private readonly ICurrentDateTime _currentDateTime;
    private readonly ICurrentUserContext _currentUserContext;
    private readonly IInvoiceNumberGenerator _invoiceNumberGenerator;
    private readonly IAppLogger<CreateManualInvoiceCommandHandler> _logger;
    private readonly IQuotationNumberGenerator _quotationNumberGenerator;
    private readonly IUnitOfWork _unitOfWork;

    public CreateManualInvoiceCommandHandler(
        IBillingRepository billingRepository,
        IBillingCalculationService billingCalculationService,
        IInvoiceNumberGenerator invoiceNumberGenerator,
        IQuotationNumberGenerator quotationNumberGenerator,
        BillingAccessService billingAccessService,
        IAuditLogRepository auditLogRepository,
        IUnitOfWork unitOfWork,
        ICurrentDateTime currentDateTime,
        ICurrentUserContext currentUserContext,
        IAppLogger<CreateManualInvoiceCommandHandler> logger)
    {
        _billingRepository = billingRepository;
        _billingCalculationService = billingCalculationService;
        _invoiceNumberGenerator = invoiceNumberGenerator;
        _quotationNumberGenerator = quotationNumberGenerator;
        _billingAccessService = billingAccessService;
        _auditLogRepository = auditLogRepository;
        _unitOfWork = unitOfWork;
        _currentDateTime = currentDateTime;
        _currentUserContext = currentUserContext;
        _logger = logger;
    }

    public async Task<InvoiceDetailResponse> Handle(CreateManualInvoiceCommand request, CancellationToken cancellationToken)
    {
        _billingAccessService.EnsureInvoiceCreateAccess();

        var jobCard = await GetBillableJobCardAsync(request, cancellationToken);
        var calculation = _billingCalculationService.CalculateInvoice(
            request.Lines.Select(line => new BillingLineCalculationInput(line.Quantity, line.UnitPrice)).ToArray(),
            request.DiscountAmount,
            request.TaxPercentage,
            0.00m);
        var quotationHeader = await BuildQuotationAsync(request, jobCard, calculation, cancellationToken);
        var invoiceHeader = await BuildInvoiceAsync(quotationHeader, calculation, cancellationToken);

        await _billingRepository.AddQuotationAsync(quotationHeader, cancellationToken);
        await _billingRepository.AddInvoiceAsync(invoiceHeader, cancellationToken);
        await _auditLogRepository.AddAsync(
            new AuditLog
            {
                UserId = _currentUserContext.UserId,
                ActionName = "CreateManualInvoice",
                EntityName = "InvoiceHeader",
                EntityId = invoiceHeader.InvoiceNumber,
                TraceId = _currentUserContext.TraceId,
                StatusName = invoiceHeader.CurrentStatus.ToString(),
                NewValues = invoiceHeader.InvoiceNumber,
                CreatedBy = _currentUserContext.UserName,
                DateCreated = _currentDateTime.UtcNow,
                IPAddress = _currentUserContext.IPAddress
            },
            cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        var savedInvoice = await _billingRepository.GetInvoiceByIdAsync(invoiceHeader.InvoiceHeaderId, cancellationToken)
            ?? throw new AppException(ErrorCodes.NotFound, "The new invoice could not be reloaded.", 404);

        _logger.LogInformation("Manual invoice {InvoiceNumber} created.", savedInvoice.InvoiceNumber);

        return BillingResponseMapper.ToInvoiceDetail(savedInvoice);
    }

    private async Task<JobCard> GetBillableJobCardAsync(CreateManualInvoiceCommand request, CancellationToken cancellationToken)
    {
        var jobCard = await _billingRepository.GetJobCardByServiceRequestIdForUpdateAsync(request.ServiceRequestId, cancellationToken)
            ?? throw new AppException(ErrorCodes.NotFound, "This service request has no job card yet, so it cannot be billed.", 404);

        if (jobCard.ServiceRequest?.Booking?.CustomerId != request.CustomerId)
        {
            throw new AppException(ErrorCodes.ValidationFailure, "The service request belongs to another customer.", 400);
        }

        // One job card carries one estimate, and the invoice hangs from it.
        if (await _billingRepository.GetQuotationByJobCardIdAsync(jobCard.JobCardId, cancellationToken) is not null)
        {
            throw new AppException(
                ErrorCodes.QuotationAlreadyExists,
                "This job already has an estimate. Raise the invoice from the estimate.",
                409);
        }

        return jobCard;
    }

    private async Task<QuotationHeader> BuildQuotationAsync(
        CreateManualInvoiceCommand request,
        JobCard jobCard,
        BillingCalculationResult calculation,
        CancellationToken cancellationToken)
    {
        string quotationNumber;

        do
        {
            quotationNumber = _quotationNumberGenerator.GenerateNumber();
        }
        while (await _billingRepository.QuotationNumberExistsAsync(quotationNumber, cancellationToken));

        // Invoiced and never approved: the customer was not asked, and the record says so.
        var quotationHeader = new QuotationHeader
        {
            QuotationNumber = quotationNumber,
            JobCard = jobCard,
            CustomerId = request.CustomerId,
            CurrentStatus = QuotationStatus.Invoiced,
            QuotationDateUtc = _currentDateTime.UtcNow,
            SubTotalAmount = calculation.SubTotalAmount,
            DiscountAmount = calculation.DiscountAmount,
            TaxPercentage = calculation.TaxPercentage,
            TaxAmount = calculation.TaxAmount,
            GrandTotalAmount = calculation.GrandTotalAmount,
            Comments = string.IsNullOrWhiteSpace(request.Remarks) ? null : request.Remarks.Trim(),
            CreatedBy = _currentUserContext.UserName,
            DateCreated = _currentDateTime.UtcNow,
            IPAddress = _currentUserContext.IPAddress
        };

        foreach (var line in request.Lines)
        {
            quotationHeader.Lines.Add(new QuotationLine
            {
                LineType = Enum.Parse<QuotationLineType>(line.LineType, true),
                LineDescription = line.LineDescription.Trim(),
                Quantity = line.Quantity,
                UnitPrice = line.UnitPrice,
                LineAmount = _billingCalculationService.CalculateLineAmount(line.Quantity, line.UnitPrice),
                CreatedBy = _currentUserContext.UserName,
                DateCreated = _currentDateTime.UtcNow,
                IPAddress = _currentUserContext.IPAddress
            });
        }

        return quotationHeader;
    }

    private async Task<InvoiceHeader> BuildInvoiceAsync(
        QuotationHeader quotationHeader,
        BillingCalculationResult calculation,
        CancellationToken cancellationToken)
    {
        var invoiceHeader = new InvoiceHeader
        {
            InvoiceNumber = await GenerateUniqueInvoiceNumberAsync(cancellationToken),
            QuotationHeader = quotationHeader,
            CustomerId = quotationHeader.CustomerId,
            CurrentStatus = calculation.InvoicePaymentStatus,
            InvoiceDateUtc = _currentDateTime.UtcNow,
            SubTotalAmount = calculation.SubTotalAmount,
            DiscountAmount = calculation.DiscountAmount,
            TaxPercentage = calculation.TaxPercentage,
            TaxAmount = calculation.TaxAmount,
            GrandTotalAmount = calculation.GrandTotalAmount,
            PaidAmount = calculation.PaidAmount,
            BalanceAmount = calculation.BalanceAmount,
            CreatedBy = _currentUserContext.UserName,
            DateCreated = _currentDateTime.UtcNow,
            IPAddress = _currentUserContext.IPAddress
        };

        foreach (var line in quotationHeader.Lines)
        {
            invoiceHeader.Lines.Add(new InvoiceLine
            {
                QuotationLine = line,
                LineType = line.LineType,
                LineDescription = line.LineDescription,
                Quantity = line.Quantity,
                UnitPrice = line.UnitPrice,
                LineAmount = line.LineAmount,
                CreatedBy = _currentUserContext.UserName,
                DateCreated = _currentDateTime.UtcNow,
                IPAddress = _currentUserContext.IPAddress
            });
        }

        invoiceHeader.BillingStatusHistories.Add(new BillingStatusHistory
        {
            QuotationHeader = quotationHeader,
            EntityType = BillingEntityType.Invoice,
            StatusName = invoiceHeader.CurrentStatus.ToString(),
            Remarks = "Invoice created by the office without a customer estimate.",
            StatusDateUtc = _currentDateTime.UtcNow,
            CreatedBy = _currentUserContext.UserName,
            DateCreated = _currentDateTime.UtcNow,
            IPAddress = _currentUserContext.IPAddress
        });

        return invoiceHeader;
    }

    private async Task<string> GenerateUniqueInvoiceNumberAsync(CancellationToken cancellationToken)
    {
        while (true)
        {
            var invoiceNumber = _invoiceNumberGenerator.GenerateNumber();

            if (!await _billingRepository.InvoiceNumberExistsAsync(invoiceNumber, cancellationToken))
            {
                return invoiceNumber;
            }
        }
    }
}
