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
            return NotFound();
        }

        return Ok(result);
    }

    [HttpGet]
    public async Task<ActionResult<List<AuditEventResponse>>> GetAll(
    [FromQuery] int pageNumber = 1,
    [FromQuery] int pageSize = 10)
    {
        if (pageNumber < 1 || pageSize < 1 || pageSize > 100)
        {
            return BadRequest("Invalid pagination parameters.");
        }

        var result = await _auditEventService.GetAllAsync(
            pageNumber,
            pageSize);

        return Ok(result);
    }
}