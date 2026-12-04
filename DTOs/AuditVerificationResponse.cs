namespace AuditLog.Api.DTOs;

public class AuditVerificationResponse
{
    public bool IsValid { get; set; }

    public long? FirstInvalidSequenceNumber { get; set; }

    public string? ViolationType { get; set; }

    public string Message { get; set; } = string.Empty;

    public long VerifiedRecords { get; set; }
}