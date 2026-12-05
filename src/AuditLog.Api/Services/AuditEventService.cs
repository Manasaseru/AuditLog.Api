using AuditLog.Api.Data;
using AuditLog.Api.DTOs;
using AuditLog.Api.Interfaces;
using AuditLog.Api.Models;
using Microsoft.EntityFrameworkCore;
using AuditLog.Api.Helpers;
using System.Data;
using System.Text.Json.Nodes;
namespace AuditLog.Api.Services;
using System.Security.Cryptography;
using System.Text.Json;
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
    DateTime? to,
    bool? includeArchived)
    {
        var query = _context.AuditEvents
            .AsNoTracking()
            .AsQueryable();
        if (!includeArchived ?? false)
        {
            query = query.Where(e =>
                !_context.AuditEventArchives.Any(a =>
                    a.SequenceNumber == e.SequenceNumber));
        }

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

    public async Task<int> ArchiveBeforeAsync(
    DateTime cutoffUtc,
    string archivedBy,
    string reason)
    {
        if (string.IsNullOrWhiteSpace(archivedBy) ||
            archivedBy.Length > 100)
        {
            throw new ArgumentException("Invalid archivedBy value.");
        }

        if (string.IsNullOrWhiteSpace(reason) ||
            reason.Length > 1000)
        {
            throw new ArgumentException("Invalid archive reason.");
        }

        cutoffUtc = cutoffUtc.Kind switch
        {
            DateTimeKind.Local => cutoffUtc.ToUniversalTime(),
            DateTimeKind.Unspecified =>
                DateTime.SpecifyKind(cutoffUtc, DateTimeKind.Utc),
            _ => cutoffUtc
        };

        await using var transaction =
            await _context.Database.BeginTransactionAsync(
                IsolationLevel.Serializable);

        var recordsToArchive = await _context.AuditEvents
            .Where(e => e.TimestampUtc < cutoffUtc)
            .Where(e => !_context.AuditEventArchives.Any(a =>
                a.SequenceNumber == e.SequenceNumber))
            .ToListAsync();

        var archiveEntries = recordsToArchive.Select(e =>
            new AuditEventArchive
            {
                SequenceNumber = e.SequenceNumber,
                ArchivedAtUtc = DateTime.UtcNow,
                ArchivedBy = archivedBy,
                Reason = reason
            }).ToList();

        _context.AuditEventArchives.AddRange(archiveEntries);

        await _context.SaveChangesAsync();
        await transaction.CommitAsync();

        return archiveEntries.Count;
    }


    public async Task<RedactedAuditPayloadResponse?> RedactPayloadAsync(
        long sequenceNumber,
        List<string> jsonPaths,
        string redactedBy,
        string reason)
    {
        if (jsonPaths == null || jsonPaths.Count == 0)
            throw new ArgumentException("At least one JSON path is required.");

        if (jsonPaths.Any(string.IsNullOrWhiteSpace) ||
            jsonPaths.Distinct(StringComparer.Ordinal).Count() != jsonPaths.Count)
            throw new ArgumentException("JSON paths must be non-empty and unique.");

        if (string.IsNullOrWhiteSpace(redactedBy) || redactedBy.Length > 100)
            throw new ArgumentException("Invalid redactedBy value.");

        if (string.IsNullOrWhiteSpace(reason) || reason.Length > 1000)
            throw new ArgumentException("Invalid redaction reason.");

        var auditEvent = await _context.AuditEvents
            .AsNoTracking()
            .FirstOrDefaultAsync(e => e.SequenceNumber == sequenceNumber);

        if (auditEvent == null)
            return null;

        JsonNode? payload;

        try
        {
            payload = JsonNode.Parse(auditEvent.PayloadJson);
        }
        catch (JsonException)
        {
            throw new InvalidOperationException(
                "The stored audit payload is not valid JSON.");
        }

        if (payload is not JsonObject root)
        {
            throw new InvalidOperationException(
                "Redaction requires a JSON object payload.");
        }

        foreach (var path in jsonPaths)
        {
            var parts = path.Split('.');

            if (parts.Any(string.IsNullOrWhiteSpace))
                throw new ArgumentException($"Invalid JSON path: {path}");

            JsonObject current = root;

            for (int i = 0; i < parts.Length - 1; i++)
            {
                if (!current.TryGetPropertyValue(
                    parts[i], out JsonNode? child) ||
                    child is not JsonObject childObject)
                {
                    throw new ArgumentException(
                        $"JSON path does not exist or is not an object: {path}");
                }

                current = childObject;
            }

            string propertyName = parts[^1];

            if (!current.ContainsKey(propertyName))
            {
                throw new ArgumentException(
                    $"JSON property does not exist: {path}");
            }

            current[propertyName] = JsonValue.Create("[REDACTED]");
        }

        string redactedPayloadJson = root.ToJsonString();

        string redactedPathsJson = JsonSerializer.Serialize(jsonPaths);

        DateTime redactedAtUtc = DateTime.UtcNow;

        string redactionHash = AuditHashHelper.ComputeRedactionHash(
            sequenceNumber,
            auditEvent.RecordHash,
            redactedPayloadJson,
            redactedPathsJson,
            redactedAtUtc,
            redactedBy,
            reason);

        var redaction = new AuditEventRedaction
        {
            SequenceNumber = sequenceNumber,
            OriginalRecordHash = auditEvent.RecordHash,
            RedactedPayloadJson = redactedPayloadJson,
            RedactedJsonPathsJson = redactedPathsJson,
            RedactedAtUtc = redactedAtUtc,
            RedactedBy = redactedBy,
            Reason = reason,
            RedactionHash = redactionHash
        };

        _context.AuditEventRedactions.Add(redaction);

        await _context.SaveChangesAsync();

        return new RedactedAuditPayloadResponse
        {
            SequenceNumber = sequenceNumber,
            OriginalRecordHash = auditEvent.RecordHash,
            RedactedPayloadJson = redactedPayloadJson,
            RedactedJsonPaths = jsonPaths,
            RedactedAtUtc = redactedAtUtc,
            RedactedBy = redactedBy,
            Reason = reason,
            RedactionHash = redactionHash
        };
    }


    public async Task<byte[]> ExportBundleAsync()
    {
        await using var transaction =
            await _context.Database.BeginTransactionAsync(
                IsolationLevel.Serializable);

        // Verify the complete original audit chain before exporting.
        var verification = await VerifyAsync();

        if (!verification.IsValid)
        {
            throw new InvalidOperationException(
                $"Export rejected because the audit chain is invalid: {verification.Message}");
        }

        var auditEvents = await _context.AuditEvents
            .AsNoTracking()
            .OrderBy(e => e.SequenceNumber)
            .ToListAsync();

        var archives = await _context.AuditEventArchives
            .AsNoTracking()
            .OrderBy(e => e.SequenceNumber)
            .ToListAsync();

        var redactions = await _context.AuditEventRedactions
            .AsNoTracking()
            .OrderBy(e => e.SequenceNumber)
            .ThenBy(e => e.Id)
            .ToListAsync();

        DateTime exportedAtUtc = DateTime.UtcNow;

        var payload = new AuditExportPayload
        {
            SchemaVersion = 1,
            ExportedAtUtc = exportedAtUtc,
            AuditEvents = auditEvents.Select(MapToResponse).ToList(),
            Archives = archives,
            Redactions = redactions
        };

        // Calculate a digest over the exact serialized payload.
        byte[] payloadBytes =
            JsonSerializer.SerializeToUtf8Bytes(payload);

        string payloadHash =
            Convert.ToHexString(SHA256.HashData(payloadBytes));

        string genesisHash = new string('0', 64);

        string finalRecordHash = auditEvents.Count > 0
            ? auditEvents[^1].RecordHash
            : genesisHash;

        var manifest = new AuditExportManifest
        {
            HashAlgorithm = "SHA-256",
            ChainVerified = verification.IsValid,
            RecordCount = auditEvents.Count,
            ArchivedRecordCount = archives.Count,
            RedactionCount = redactions.Count,
            GenesisHash = genesisHash,
            FinalRecordHash = finalRecordHash,
            PayloadSha256 = payloadHash,
            GeneratedAtUtc = exportedAtUtc
        };

        var bundle = new AuditExportBundle
        {
            Payload = payload,
            Manifest = manifest
        };

        await transaction.CommitAsync();

        return JsonSerializer.SerializeToUtf8Bytes(bundle);
    }


    public Task<AuditExportVerificationResponse> VerifyExportBundleAsync(
        AuditExportBundle bundle)
    {
        if (bundle?.Payload == null || bundle.Manifest == null)
        {
            return Task.FromResult(new AuditExportVerificationResponse
            {
                Message = "Export bundle or manifest is missing."
            });
        }

        var payload = bundle.Payload;
        var manifest = bundle.Manifest;

        var auditEvents = payload.AuditEvents ?? new();
        var archives = payload.Archives ?? new();
        var redactions = payload.Redactions ?? new();

        // 1. Verify the serialized payload checksum.
        byte[] payloadBytes = JsonSerializer.SerializeToUtf8Bytes(payload);

        string calculatedPayloadHash =
            Convert.ToHexString(SHA256.HashData(payloadBytes));

        bool payloadHashValid = string.Equals(
            calculatedPayloadHash,
            manifest.PayloadSha256,
            StringComparison.OrdinalIgnoreCase);

        // 2. Verify the original audit hash chain.
        string expectedPreviousHash = new string('0', 64);
        long expectedSequence = 1;
        long verifiedRecords = 0;
        bool chainValid = true;

        foreach (var auditEvent in auditEvents.OrderBy(e => e.SequenceNumber))
        {
            if (auditEvent.SequenceNumber != expectedSequence ||
                !string.Equals(
                    auditEvent.PreviousHash,
                    expectedPreviousHash,
                    StringComparison.OrdinalIgnoreCase))
            {
                chainValid = false;
                break;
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
                calculatedHash,
                auditEvent.RecordHash,
                StringComparison.OrdinalIgnoreCase))
            {
                chainValid = false;
                break;
            }

            expectedPreviousHash = auditEvent.RecordHash;
            expectedSequence++;
            verifiedRecords++;
        }

        string expectedFinalHash = auditEvents.Count > 0
            ? auditEvents.OrderBy(e => e.SequenceNumber).Last().RecordHash
            : new string('0', 64);

        // 3. Verify redaction hashes and their original record references.
        bool redactionsValid = true;

        foreach (var redaction in redactions)
        {
            var originalEvent = auditEvents.FirstOrDefault(
                e => e.SequenceNumber == redaction.SequenceNumber);

            if (originalEvent == null ||
                !string.Equals(
                    originalEvent.RecordHash,
                    redaction.OriginalRecordHash,
                    StringComparison.OrdinalIgnoreCase))
            {
                redactionsValid = false;
                break;
            }

            string calculatedRedactionHash =
                AuditHashHelper.ComputeRedactionHash(
                    redaction.SequenceNumber,
                    redaction.OriginalRecordHash,
                    redaction.RedactedPayloadJson,
                    redaction.RedactedJsonPathsJson,
                    redaction.RedactedAtUtc,
                    redaction.RedactedBy,
                    redaction.Reason);

            if (!string.Equals(
                calculatedRedactionHash,
                redaction.RedactionHash,
                StringComparison.OrdinalIgnoreCase))
            {
                redactionsValid = false;
                break;
            }
        }

        // 4. Verify archive references and manifest metadata.
        bool archivesValid =
            archives.Select(a => a.SequenceNumber).Distinct().Count()
                == archives.Count &&
            archives.All(a =>
                auditEvents.Any(e => e.SequenceNumber == a.SequenceNumber));

        bool manifestValid =
            manifest.HashAlgorithm == "SHA-256" &&
            manifest.ChainVerified &&
            manifest.RecordCount == auditEvents.Count &&
            manifest.ArchivedRecordCount == archives.Count &&
            manifest.RedactionCount == redactions.Count &&
            manifest.GenesisHash == new string('0', 64) &&
            string.Equals(
                manifest.FinalRecordHash,
                expectedFinalHash,
                StringComparison.OrdinalIgnoreCase);

        bool isValid =
            payloadHashValid &&
            chainValid &&
            redactionsValid &&
            archivesValid &&
            manifestValid;

        return Task.FromResult(new AuditExportVerificationResponse
        {
            IsValid = isValid,
            PayloadHashValid = payloadHashValid,
            ChainValid = chainValid,
            RedactionsValid = redactionsValid && archivesValid && manifestValid,
            VerifiedRecords = verifiedRecords,
            Message = isValid
                ? "Export bundle verification successful. All integrity checks passed."
                : "Export bundle verification failed. One or more integrity checks did not pass."
        });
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