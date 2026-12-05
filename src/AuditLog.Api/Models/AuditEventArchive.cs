namespace AuditLog.Api.Models;

public class AuditEventArchive
{
    public long Id { get; set; }

    public long SequenceNumber { get; set; }

    public DateTime ArchivedAtUtc { get; set; }

    public string ArchivedBy { get; set; } = string.Empty;

    public string Reason { get; set; } = string.Empty;
}