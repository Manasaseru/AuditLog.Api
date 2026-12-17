using AuditLog.Api.DTOs;
using AuditLog.Api.Interfaces;
using Microsoft.AspNetCore.Mvc;

namespace AuditLog.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
public class AuditEventsController : ControllerBase
{
    private readonly IAuditEventService _auditEventService;

    public AuditEventsController(
        IAuditEventService auditEventService)
    {
        _auditEventService = auditEventService;
    }

    [HttpPost]
    public async Task<ActionResult<AuditEventResponse>> Create(
        [FromBody] CreateAuditEventRequest request)
    {
        var result = await _auditEventService.CreateAsync(request);

        return CreatedAtAction(
            nameof(GetById),
            new { id = result.Id },
            result);
    }

    [HttpGet("{id:long}")]
    public async Task<ActionResult<AuditEventResponse>> GetById(long id)
    {
        var result = await _auditEventService.GetByIdAsync(id);

        if (result == null)
        {
            return Problem(
                detail: $"Audit event {id} was not found.",
                statusCode: StatusCodes.Status404NotFound,
                title: "Not Found");
        }

        return Ok(result);
    }

    [HttpGet]
    public async Task<ActionResult<List<AuditEventResponse>>> GetAll(
    [FromQuery] int pageNumber = 1,
    [FromQuery] int pageSize = 10,
    [FromQuery] string? actorId = null,
    [FromQuery] string? eventType = null,
    [FromQuery] string? resourceId = null,
    [FromQuery] string? resourceType = null,
    [FromQuery] DateTime? from = null,
    [FromQuery] DateTime? to = null,
    [FromQuery] bool includeArchived = false)
    {
        if (pageNumber < 1 || pageSize < 1 || pageSize > 100)
        {
            return Problem(
                detail: "Invalid pagination parameters.",
                statusCode: StatusCodes.Status400BadRequest,
                title: "Invalid request");
        }

        if (from.HasValue && to.HasValue && from.Value > to.Value)
        {
            return Problem(
                detail: "'from' date must be earlier than or equal to 'to' date.",
                statusCode: StatusCodes.Status400BadRequest,
                title: "Invalid request");
        }

        var result = await _auditEventService.GetAllAsync(
            pageNumber,
            pageSize,
            actorId,
            eventType,
            resourceId,
            resourceType,
            from,
            to,
            includeArchived);

        return Ok(result);
    }

    [HttpPost("archive")]
    public async Task<IActionResult> Archive(
    [FromBody] ArchiveAuditEventsRequest request)
    {
        var archivedCount = await _auditEventService.ArchiveBeforeAsync(
            request.CutoffUtc,
            request.ArchivedBy,
            request.Reason);

        return Ok(new
        {
            message = "Archival completed successfully.",
            archivedRecords = archivedCount,
            cutoffUtc = request.CutoffUtc
        });
    }

    [HttpPost("archive/retention")]
    public async Task<IActionResult> ArchiveByRetentionPolicy(
    [FromBody] ArchiveRetentionRequest request)
    {
        var archivedCount =
            await _auditEventService.ArchiveByRetentionPolicyAsync(
                request.ArchivedBy,
                request.Reason);

        return Ok(new
        {
            message = "Retention-based archival completed successfully.",
            archivedRecords = archivedCount
        });
    }

    [HttpPost("{sequenceNumber:long}/redact")]
    public async Task<IActionResult> Redact(
    long sequenceNumber,
    [FromBody] RedactAuditPayloadRequest request)
    {
        var result = await _auditEventService.RedactPayloadAsync(
            sequenceNumber,
            request.JsonPaths,
            request.RedactedBy,
            request.Reason);

        if (result == null)
        {
            return Problem(
                detail: $"Audit event {sequenceNumber} was not found.",
                statusCode: StatusCodes.Status404NotFound,
                title: "Not Found");
        }

        return Ok(result);
    }

    [HttpGet("export")]
    public async Task<IActionResult> Export()
    {
        byte[] exportBytes =
            await _auditEventService.ExportBundleAsync();

        return File(
            exportBytes,
            "application/json",
            $"audit-export-{DateTime.UtcNow:yyyyMMddHHmmss}.json");
    }

    [HttpPost("export/verify")]
    public async Task<IActionResult> VerifyExport(
    [FromBody] AuditExportBundle bundle)
    {
        var result =
            await _auditEventService.VerifyExportBundleAsync(bundle);

        if (!result.IsValid)
        {
            var problemDetails = new ProblemDetails
            {
                Status = StatusCodes.Status400BadRequest,
                Title = "Export verification failed",
                Detail = result.Message,
                Instance = Request.Path
            };
            problemDetails.Extensions["payloadHashValid"] = result.PayloadHashValid;
            problemDetails.Extensions["chainValid"] = result.ChainValid;
            problemDetails.Extensions["redactionsValid"] = result.RedactionsValid;
            problemDetails.Extensions["verifiedRecords"] = result.VerifiedRecords;
            problemDetails.Extensions["traceId"] = HttpContext.TraceIdentifier;

            return BadRequest(problemDetails);
        }

        return Ok(result);
    }

    [HttpGet("/audit/verify")]
    public async Task<ActionResult<AuditVerificationResponse>> Verify()
    {
        var result = await _auditEventService.VerifyAsync();

        return Ok(result);
    }
}