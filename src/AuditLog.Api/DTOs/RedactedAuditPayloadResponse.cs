namespace AuditLog.Api.DTOs;

public class RedactedAuditPayloadResponse
{
    public long SequenceNumber { get; set; }

    public string OriginalRecordHash { get; set; } = string.Empty;

    public string RedactedPayloadJson { get; set; } = string.Empty;

    public List<string> RedactedJsonPaths { get; set; } = new();

    public DateTime RedactedAtUtc { get; set; }

    public string RedactedBy { get; set; } = string.Empty;

    public string Reason { get; set; } = string.Empty;

    public string RedactionHash { get; set; } = string.Empty;
}