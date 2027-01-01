using Coolzo.Application.Common.Interfaces;
using Coolzo.Domain.Entities;
using Coolzo.Domain.Enums;
using Coolzo.Shared.Constants;
using Coolzo.Shared.Exceptions;
using Coolzo.Shared.Models;
using FluentValidation;
using MediatR;

namespace Coolzo.Application.Features.DocumentFiles;

public static class DocumentFileRules
{
    public const int MaxBytes = 2 * 1024 * 1024;

    // The type comes from the first bytes of the file; the name and the declared type are not trusted.
    public static (string ContentType, string Extension)? Detect(byte[] content)
    {
        if (content.AsSpan().StartsWith("%PDF-"u8))
        {
            return ("application/pdf", ".pdf");
        }

        if (content.AsSpan().StartsWith(new byte[] { 0xFF, 0xD8, 0xFF }))
        {
            return ("image/jpeg", ".jpg");
        }

        if (content.AsSpan().StartsWith(new byte[] { 0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A }))
        {
            return ("image/png", ".png");
        }

        return null;
    }

    public static string SafeName(string? fileName, string extension)
    {
        var name = Path.GetFileNameWithoutExtension(fileName ?? string.Empty);
        var safe = new string(name.Where(character => char.IsAsciiLetterOrDigit(character) || character is ' ' or '-' or '_').Take(100).ToArray()).Trim();

        return (safe.Length == 0 ? "document" : safe) + extension;
    }
}

public sealed record UploadDocumentFileCommand(
    long TechnicianId,
    long TechnicianDocumentId,
    string? FileName,
    byte[] Content) : IRequest<string>;

public sealed class UploadDocumentFileCommandValidator : AbstractValidator<UploadDocumentFileCommand>
{
    public UploadDocumentFileCommandValidator()
    {
        RuleFor(request => request.TechnicianId).GreaterThan(0);
        RuleFor(request => request.TechnicianDocumentId).GreaterThan(0);
        RuleFor(request => request.Content)
            .Cascade(CascadeMode.Stop)
            .NotEmpty().WithMessage("Choose a file.")
            .Must(content => content.Length <= DocumentFileRules.MaxBytes).WithMessage("The file must be 2 MB or smaller.")
            .Must(content => DocumentFileRules.Detect(content) is not null).WithMessage("Only PDF, JPG and PNG files are accepted.");
    }
}

public sealed class UploadDocumentFileCommandHandler : IRequestHandler<UploadDocumentFileCommand, string>
{
    private readonly IAuditLogRepository _auditLogRepository;
    private readonly ICurrentDateTime _currentDateTime;
    private readonly ICurrentUserContext _currentUserContext;
    private readonly IGapPhaseERepository _documentRepository;
    private readonly ITechnicianDocumentFileRepository _fileRepository;
    private readonly IUnitOfWork _unitOfWork;

    public UploadDocumentFileCommandHandler(
        IGapPhaseERepository documentRepository,
        ITechnicianDocumentFileRepository fileRepository,
        IAuditLogRepository auditLogRepository,
        IUnitOfWork unitOfWork,
        ICurrentDateTime currentDateTime,
        ICurrentUserContext currentUserContext)
    {
        _documentRepository = documentRepository;
        _fileRepository = fileRepository;
        _auditLogRepository = auditLogRepository;
        _unitOfWork = unitOfWork;
        _currentDateTime = currentDateTime;
        _currentUserContext = currentUserContext;
    }

    public async Task<string> Handle(UploadDocumentFileCommand request, CancellationToken cancellationToken)
    {
        var document = await _documentRepository.GetTechnicianDocumentAsync(request.TechnicianId, request.TechnicianDocumentId, false, cancellationToken)
            ?? throw new AppException(ErrorCodes.NotFound, "The document could not be found.", 404);

        // A checked document keeps the file that was checked.
        if (document.VerificationStatus != TechnicianDocumentStatus.Uploaded)
        {
            throw new AppException(ErrorCodes.ValidationFailure, "This document has already been checked. Record it again to attach a new file.", 409);
        }

        var type = DocumentFileRules.Detect(request.Content)!.Value;
        var fileName = DocumentFileRules.SafeName(request.FileName, type.Extension);
        var now = _currentDateTime.UtcNow;

        await _fileRepository.RetireExistingAsync(document.TechnicianDocumentId, _currentUserContext.UserName, now, cancellationToken);
        await _fileRepository.AddAsync(
            new TechnicianDocumentFile
            {
                TechnicianDocumentId = document.TechnicianDocumentId,
                FileName = fileName,
                ContentType = type.ContentType,
                FileSizeBytes = request.Content.Length,
                FileContent = request.Content,
                CreatedBy = _currentUserContext.UserName,
                DateCreated = now,
                IPAddress = _currentUserContext.IPAddress
            },
            cancellationToken);

        // Tells the screens that the file is held here and fetched through the API.
        document.StorageUrl = $"db:{fileName}";
        document.UpdatedBy = _currentUserContext.UserName;
        document.LastUpdated = now;

        await _auditLogRepository.AddAsync(
            new AuditLog
            {
                UserId = _currentUserContext.UserId,
                ActionName = "UploadTechnicianDocumentFile",
                EntityName = nameof(TechnicianDocument),
                EntityId = document.TechnicianDocumentId.ToString(),
                TraceId = _currentUserContext.TraceId,
                StatusName = "Success",
                NewValues = $"{type.ContentType}, {request.Content.Length} bytes",
                CreatedBy = _currentUserContext.UserName,
                DateCreated = now,
                IPAddress = _currentUserContext.IPAddress
            },
            cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return fileName;
    }
}

public sealed record GetDocumentFileQuery(long TechnicianId, long TechnicianDocumentId) : IRequest<TechnicianDocumentFile>;

public sealed class GetDocumentFileQueryHandler : IRequestHandler<GetDocumentFileQuery, TechnicianDocumentFile>
{
    private readonly IGapPhaseERepository _documentRepository;
    private readonly ITechnicianDocumentFileRepository _fileRepository;

    public GetDocumentFileQueryHandler(IGapPhaseERepository documentRepository, ITechnicianDocumentFileRepository fileRepository)
    {
        _documentRepository = documentRepository;
        _fileRepository = fileRepository;
    }

    public async Task<TechnicianDocumentFile> Handle(GetDocumentFileQuery request, CancellationToken cancellationToken)
    {
        // The document must belong to the technician in the address.
        var document = await _documentRepository.GetTechnicianDocumentAsync(request.TechnicianId, request.TechnicianDocumentId, true, cancellationToken)
            ?? throw new AppException(ErrorCodes.NotFound, "The document could not be found.", 404);

        return await _fileRepository.GetCurrentAsync(document.TechnicianDocumentId, cancellationToken)
            ?? throw new AppException(ErrorCodes.NotFound, "No file is attached to this document.", 404);
    }
}
