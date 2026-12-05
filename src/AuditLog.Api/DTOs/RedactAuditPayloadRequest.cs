using System.ComponentModel.DataAnnotations;

namespace AuditLog.Api.DTOs;

public class RedactAuditPayloadRequest
{
    [Required]
    [MinLength(1)]
    public List<string> JsonPaths { get; set; } = new();

    [Required]
    [StringLength(100, MinimumLength = 1)]
    public string RedactedBy { get; set; } = string.Empty;

    [Required]
    [StringLength(1000, MinimumLength = 1)]
    public string Reason { get; set; } = string.Empty;
}