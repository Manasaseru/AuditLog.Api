using System.ComponentModel.DataAnnotations;

namespace AuditLog.Api.DTOs;

public class ComplianceAccessReportRequest
{
    public DateTime? FromUtc { get; set; }

    public DateTime? ToUtc { get; set; }

    [StringLength(100)]
    public string? ActorId { get; set; }

    [StringLength(100)]
    public string? AccountId { get; set; }

    [RegularExpression("View|Search|Export")]
    public string? Operation { get; set; }

    [RegularExpression("Granted|Denied")]
    public string? Outcome { get; set; }

    [Range(1, int.MaxValue)]
    public int PageNumber { get; set; } = 1;

    [Range(1, 100)]
    public int PageSize { get; set; } = 20;
}