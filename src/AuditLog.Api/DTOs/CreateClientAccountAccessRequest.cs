using System.ComponentModel.DataAnnotations;

namespace AuditLog.Api.DTOs;

public class CreateClientAccountAccessRequest
{
    [Required]
    [StringLength(100)]
    public string ActorId { get; set; } = string.Empty;

    [Required]
    [StringLength(100)]
    public string AccountId { get; set; } = string.Empty;

    [Required]
    [RegularExpression("View|Search|Export")]
    public string Operation { get; set; } = string.Empty;

    [Required]
    [RegularExpression("Granted|Denied")]
    public string Outcome { get; set; } = string.Empty;

    [StringLength(100)]
    public string? ApplicationName { get; set; }

    [StringLength(100)]
    public string? CorrelationId { get; set; }

    [StringLength(500)]
    public string? Reason { get; set; }
}