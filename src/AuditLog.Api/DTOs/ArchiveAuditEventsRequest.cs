using System.ComponentModel.DataAnnotations;

namespace AuditLog.Api.DTOs;

public class ArchiveAuditEventsRequest
{
    [Required]
    public DateTime CutoffUtc { get; set; }

    [Required]
    [StringLength(100, MinimumLength = 1)]
    public string ArchivedBy { get; set; } = string.Empty;

    [Required]
    [StringLength(1000, MinimumLength = 1)]
    public string Reason { get; set; } = string.Empty;
}

public class ArchiveRetentionRequest
{
    public string ArchivedBy { get; set; } = string.Empty;

    public string Reason { get; set; } = string.Empty;
}