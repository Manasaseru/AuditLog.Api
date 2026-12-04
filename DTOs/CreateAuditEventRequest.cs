using System.ComponentModel.DataAnnotations;
using System.Text.Json;
using AuditLog.Api.Helpers;
namespace AuditLog.Api.DTOs;

public class CreateAuditEventRequest
{
    [Required]
    [StringLength(100)]
    public string EventType { get; set; } = string.Empty;

    [Required]
    [StringLength(100)]
    public string ActorId { get; set; } = string.Empty;

    [Required]
    [StringLength(100)]
    public string ResourceType { get; set; } = string.Empty;

    [Required]
    [StringLength(100)]
    public string ResourceId { get; set; } = string.Empty;

    [JsonObjectValidation]
    [Required]
    public JsonElement PayloadJson { get; set; }
}