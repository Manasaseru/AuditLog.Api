namespace AuditLog.Api.Models;

public class AuditEventRedaction
{
    public long Id { get; set; }

    public long SequenceNumber { get; set; }

    public string OriginalRecordHash { get; set; } = string.Empty;

    public string RedactedPayloadJson { get; set; } = string.Empty;

    public string RedactedJsonPathsJson { get; set; } = string.Empty;

    public DateTime RedactedAtUtc { get; set; }

    public string RedactedBy { get; set; } = string.Empty;

    public string Reason { get; set; } = string.Empty;

    public string RedactionHash { get; set; } = string.Empty;
}