namespace AuditLog.Api.DTOs;

public class ComplianceAccessReportResponse
{
    public int TotalRecords { get; set; }

    public int PageNumber { get; set; }

    public int PageSize { get; set; }

    public List<AuditEventResponse> Records { get; set; } = new();
}