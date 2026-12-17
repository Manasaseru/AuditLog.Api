namespace AuditLog.Api.Errors;

public sealed class AuditConflictException : InvalidOperationException
{
    public AuditConflictException(string message)
        : base(message)
    {
    }
}
