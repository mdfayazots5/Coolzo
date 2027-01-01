namespace Coolzo.Domain.Entities;

public sealed class TechnicianDocumentFile : AuditableEntity
{
    public long TechnicianDocumentFileId { get; set; }

    public long TechnicianDocumentId { get; set; }

    public string FileName { get; set; } = string.Empty;

    public string ContentType { get; set; } = string.Empty;

    public int FileSizeBytes { get; set; }

    public byte[] FileContent { get; set; } = [];

    public TechnicianDocument? TechnicianDocument { get; set; }
}
