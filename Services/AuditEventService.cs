using AuditLog.Api.Data;
using AuditLog.Api.DTOs;
using AuditLog.Api.Interfaces;
using AuditLog.Api.Models;
using Microsoft.EntityFrameworkCore;
using AuditLog.Api.Helpers;
using System.Data;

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
                    await _context.Database.BeginTransactionAsync(
                    IsolationLevel.Serializable);

        var lastEvent = await _context.AuditEvents
            .OrderByDescending(e => e.SequenceNumber)
            .FirstOrDefaultAsync();

        long sequenceNumber = (lastEvent?.SequenceNumber ?? 0) + 1;

        string previousHash =
            lastEvent?.RecordHash ?? new string('0', 64);

        DateTime timestampUtc = DateTime.UtcNow;

        string payloadJson = request.PayloadJson.GetRawText();

        string recordHash = AuditHashHelper.ComputeHash(
            sequenceNumber,
            request.EventType,
            request.ActorId,
            request.ResourceType,
            request.ResourceId,
            payloadJson,
            timestampUtc,
            previousHash);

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
    string? resourceType,
    DateTime? from,
    DateTime? to)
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

        if (from.HasValue)
            query = query.Where(e => e.TimestampUtc >= from.Value);

        if (to.HasValue)
            query = query.Where(e => e.TimestampUtc <= to.Value);

        var auditEvents = await query
            .OrderBy(e => e.SequenceNumber)
            .Skip((pageNumber - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync();

        return auditEvents.Select(MapToResponse).ToList();
    }

    public async Task<AuditVerificationResponse> VerifyAsync()
    {
        var auditEvents = await _context.AuditEvents
            .AsNoTracking()
            .OrderBy(e => e.SequenceNumber)
            .ToListAsync();

        string expectedPreviousHash = new string('0', 64);
        long expectedSequenceNumber = 1;
        long verifiedRecords = 0;

        foreach (var auditEvent in auditEvents)
        {
            if (auditEvent.SequenceNumber != expectedSequenceNumber)
            {
                return new AuditVerificationResponse
                {
                    IsValid = false,
                    FirstInvalidSequenceNumber = auditEvent.SequenceNumber,
                    ViolationType = "SequenceNumberMismatch",
                    Message = $"Expected sequence {expectedSequenceNumber}, but found {auditEvent.SequenceNumber}.",
                    VerifiedRecords = verifiedRecords
                };
            }

            if (!string.Equals(
                auditEvent.PreviousHash,
                expectedPreviousHash,
                StringComparison.OrdinalIgnoreCase))
            {
                return new AuditVerificationResponse
                {
                    IsValid = false,
                    FirstInvalidSequenceNumber = auditEvent.SequenceNumber,
                    ViolationType = "PreviousHashMismatch",
                    Message = "The previous hash does not match the preceding record.",
                    VerifiedRecords = verifiedRecords
                };
            }

            string calculatedHash = AuditHashHelper.ComputeHash(
                auditEvent.SequenceNumber,
                auditEvent.EventType,
                auditEvent.ActorId,
                auditEvent.ResourceType,
                auditEvent.ResourceId,
                auditEvent.PayloadJson,
                auditEvent.TimestampUtc,
                auditEvent.PreviousHash);

            if (!string.Equals(
                auditEvent.RecordHash,
                calculatedHash,
                StringComparison.OrdinalIgnoreCase))
            {
                return new AuditVerificationResponse
                {
                    IsValid = false,
                    FirstInvalidSequenceNumber = auditEvent.SequenceNumber,
                    ViolationType = "RecordHashMismatch",
                    Message = "The record content does not match its stored hash.",
                    VerifiedRecords = verifiedRecords
                };
            }

            expectedPreviousHash = auditEvent.RecordHash;
            expectedSequenceNumber++;
            verifiedRecords++;
        }

        return new AuditVerificationResponse
        {
            IsValid = true,
            Message = "Audit chain verification successful. No integrity violations found.",
            VerifiedRecords = verifiedRecords
        };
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