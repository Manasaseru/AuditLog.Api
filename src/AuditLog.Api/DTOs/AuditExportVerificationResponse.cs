namespace AuditLog.Api.DTOs;

public class AuditExportVerificationResponse
{
    public bool IsValid { get; set; }

    public bool PayloadHashValid { get; set; }

    public bool ChainValid { get; set; }

    public bool RedactionsValid { get; set; }

    public long VerifiedRecords { get; set; }

    public string Message { get; set; } = string.Empty;
}