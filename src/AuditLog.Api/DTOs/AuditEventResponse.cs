namespace AuditLog.Api.DTOs;

public class AuditEventResponse
{
    public long Id { get; set; }

    public long SequenceNumber { get; set; }

    public string EventType { get; set; } = string.Empty;

    public string ActorId { get; set; } = string.Empty;

    public string ResourceType { get; set; } = string.Empty;

    public string ResourceId { get; set; } = string.Empty;

    public string PayloadJson { get; set; } = string.Empty;

    public DateTime TimestampUtc { get; set; }

    public string PreviousHash { get; set; } = string.Empty;

    public string RecordHash { get; set; } = string.Empty;
}