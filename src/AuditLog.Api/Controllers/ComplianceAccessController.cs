using AuditLog.Api.DTOs;
using AuditLog.Api.Interfaces;
using Microsoft.AspNetCore.Mvc;

namespace AuditLog.Api.Controllers;

[ApiController]
[Route("api/compliance/access")]
public class ComplianceAccessController : ControllerBase
{
    private readonly IAuditEventService _auditEventService;

    public ComplianceAccessController(
        IAuditEventService auditEventService)
    {
        _auditEventService = auditEventService;
    }

    // Record client account access
    [HttpPost]
    public async Task<IActionResult> RecordAccess(
        [FromBody] CreateClientAccountAccessRequest request)
    {
        var result =
            await _auditEventService.RecordClientAccountAccessAsync(request);

        return CreatedAtAction(
            nameof(RecordAccess),
            new { id = result.Id },
            result);
    }

    // Generate compliance access report
    [HttpGet("report")]
    public async Task<IActionResult> GetReport(
        [FromQuery] ComplianceAccessReportRequest request)
    {
        var result =
            await _auditEventService.GetComplianceAccessReportAsync(request);

        return Ok(result);
    }
}