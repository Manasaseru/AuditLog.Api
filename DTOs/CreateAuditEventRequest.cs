namespace AuditLog.Api.DTOs;

public class CreateAuditEventRequest
{
    public string EventType { get; set; } = string.Empty;

    public string ActorId { get; set; } = string.Empty;

    public string ResourceType { get; set; } = string.Empty;

    public string ResourceId { get; set; } = string.Empty;

    public string PayloadJson { get; set; } = string.Empty;
}