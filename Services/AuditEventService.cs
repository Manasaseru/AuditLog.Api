using System.Security.Cryptography;
using System.Text;
using AuditLog.Api.Data;
using AuditLog.Api.DTOs;
using AuditLog.Api.Interfaces;
using AuditLog.Api.Models;
using Microsoft.EntityFrameworkCore;

namespace AuditLog.Api.Services;

public class AuditEventService : IAuditEventService
{
    private readonly AuditLogDbContext _context;

    public AuditEventService(AuditLogDbContext context)
    {
        _context = context;
    }

    public async Task<AuditEventResponse> CreateAsync(
        CreateAuditEventRequest request)
    {
        await using var transaction =
            await _context.Database.BeginTransactionAsync();

        var lastEvent = await _context.AuditEvents
            .OrderByDescending(e => e.SequenceNumber)
            .FirstOrDefaultAsync();

        long sequenceNumber = (lastEvent?.SequenceNumber ?? 0) + 1;

        string previousHash =
            lastEvent?.RecordHash ?? new string('0', 64);

        DateTime timestampUtc = DateTime.UtcNow;

        string payloadJson = request.PayloadJson.GetRawText();

    string dataToHash = string.Join("|",
            sequenceNumber,
            request.EventType,
            request.ActorId,
            request.ResourceType,
            request.ResourceId,
            payloadJson,
            timestampUtc.ToString("O"),
            previousHash);

        string recordHash = Convert.ToHexString(
            SHA256.HashData(Encoding.UTF8.GetBytes(dataToHash)));

        var auditEvent = new AuditEvent
        {
            SequenceNumber = sequenceNumber,
            EventType = request.EventType,
            ActorId = request.ActorId,
            ResourceType = request.ResourceType,
            ResourceId = request.ResourceId,
            PayloadJson = payloadJson,
            TimestampUtc = timestampUtc,
            PreviousHash = previousHash,
            RecordHash = recordHash
        };

        _context.AuditEvents.Add(auditEvent);

        await _context.SaveChangesAsync();
        await transaction.CommitAsync();

        return MapToResponse(auditEvent);
    }

    public async Task<AuditEventResponse?> GetByIdAsync(long id)
    {
        var auditEvent = await _context.AuditEvents
            .AsNoTracking()
            .FirstOrDefaultAsync(e => e.Id == id);

        return auditEvent == null
            ? null
            : MapToResponse(auditEvent);
    }

    public async Task<List<AuditEventResponse>> GetAllAsync(
    int pageNumber,
    int pageSize,
    string? actorId,
    string? eventType,
    string? resourceId,
    string? resourceType)
    {
        var query = _context.AuditEvents
            .AsNoTracking()
            .AsQueryable();

        if (!string.IsNullOrWhiteSpace(actorId))
            query = query.Where(e => e.ActorId == actorId);

        if (!string.IsNullOrWhiteSpace(eventType))
            query = query.Where(e => e.EventType == eventType);

        if (!string.IsNullOrWhiteSpace(resourceId))
            query = query.Where(e => e.ResourceId == resourceId);

        if (!string.IsNullOrWhiteSpace(resourceType))
            query = query.Where(e => e.ResourceType == resourceType);

        var auditEvents = await query
            .OrderBy(e => e.SequenceNumber)
            .Skip((pageNumber - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync();

        return auditEvents.Select(MapToResponse).ToList();
    }

    private static AuditEventResponse MapToResponse(
        AuditEvent auditEvent)
    {
        return new AuditEventResponse
        {
            Id = auditEvent.Id,
            SequenceNumber = auditEvent.SequenceNumber,
            EventType = auditEvent.EventType,
            ActorId = auditEvent.ActorId,
            ResourceType = auditEvent.ResourceType,
            ResourceId = auditEvent.ResourceId,
            PayloadJson = auditEvent.PayloadJson,
            TimestampUtc = auditEvent.TimestampUtc,
            PreviousHash = auditEvent.PreviousHash,
            RecordHash = auditEvent.RecordHash
        };
    }
}