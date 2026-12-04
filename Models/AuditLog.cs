namespace AuditLog.Api.Models
{
    public class AuditLog
    {
        public Guid Id { get; set; } = Guid.NewGuid();

        public string EventType { get; set; } = string.Empty;

        public string ActorId { get; set; } = string.Empty;

        public string ResourceType { get; set; } = string.Empty;

        public string ResourceId { get; set; } = string.Empty;

        public string PayloadJson { get; set; } = string.Empty;

        public DateTime TimestampUtc { get; set; } = DateTime.UtcNow;

        public string? PreviousHash { get; set; }

        public string RecordHash { get; set; } = string.Empty;
    }
}
