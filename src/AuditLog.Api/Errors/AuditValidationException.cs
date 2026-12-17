namespace AuditLog.Api.Errors;

public sealed class AuditValidationException : InvalidOperationException
{
    public AuditValidationException(string message)
        : base(message)
    {
    }
}
