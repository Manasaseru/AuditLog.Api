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
    private readonly IConfiguration _configuration;

    private readonly string _signingKeyId;

    private readonly AuditExportSigningService _signingService;

    public AuditEventService(AuditLogDbContext context, IConfiguration configuration, AuditExportSigningService signingService)
    {
        _context = context;
        _configuration = configuration;
        _signingKeyId = configuration["AuditExportSigning:KeyId"]
    ?? throw new InvalidOperationException(
        "Audit export signing KeyId is not configured.");
        _signingService = signingService;
    }

    /**
     * need to add duplicate entry restrction
     */
    //Create a new audit event and connect it to previous event using SHA-256 hash
    public async Task<AuditEventResponse> CreateAsync(
        CreateAuditEventRequest request)
    {
        //To avoid concurrent updates to records we use IsolationLevel.Serializable Transactions
        await using var transaction =
                    await _context.Database.BeginTransactionAsync(
                    IsolationLevel.Serializable);

        //get the latest available record by SequenceNumber
        var lastEvent = await _context.AuditEvents
            .OrderByDescending(e => e.SequenceNumber)
            .FirstOrDefaultAsync();

        //generate the sequence number based lastEvent by incrementing the sequence number
        long sequenceNumber = (lastEvent?.SequenceNumber ?? 0) + 1;

        //get the lastEvent Hash if available , else if recordhash is null  create 64-character string of 0's(gensis)
        string previousHash =
            lastEvent?.RecordHash ?? new string('0', 64);

        //get the current dateTime as Utc format
        DateTime timestampUtc = DateTime.UtcNow;

        //get payload JSON element as string string format which is required format for db storage and SHA hash calculation
        string payloadJson = request.PayloadJson.GetRawText();

        //call the helper method to the current record hash with required properties
        string recordHash = AuditHashHelper.ComputeHash(
            sequenceNumber,
            request.EventType,
            request.ActorId,
            request.ResourceType,
            request.ResourceId,
            payloadJson,
            timestampUtc,
            previousHash);

        //create the object required to store for record created 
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

        //insert the new record to AuditEvent Table
        _context.AuditEvents.Add(auditEvent);

        //save the changes
        await _context.SaveChangesAsync();
        //finialize the transaction
        await transaction.CommitAsync();
        //return the respone in the required format
        return MapToResponse(auditEvent);
    }

    //Record client account access
    public async Task<AuditEventResponse> RecordClientAccountAccessAsync(
        CreateClientAccountAccessRequest request)
    {
        if (request == null)
            throw new ArgumentNullException(nameof(request));

        string eventType = request.Outcome == "Granted"
            ? "ClientAccountAccessGranted"
            : "ClientAccountAccessDenied";

        var payload = new
        {
            Operation = request.Operation,
            Outcome = request.Outcome,
            ApplicationName = request.ApplicationName,
            CorrelationId = request.CorrelationId,
            Reason = request.Reason
        };

        var createRequest = new CreateAuditEventRequest
        {
            EventType = eventType,
            ActorId = request.ActorId,
            ResourceType = "ClientAccount",
            ResourceId = request.AccountId,
            PayloadJson = JsonSerializer.SerializeToElement(payload)
        };

        return await CreateAsync(createRequest);
    }

    // Retrieve a specific audit event by ID
    public async Task<AuditEventResponse?> GetByIdAsync(long id)
    {
        //fetch the data with Id
        var auditEvent = await _context.AuditEvents
            .AsNoTracking()
            .FirstOrDefaultAsync(e => e.Id == id);

        return auditEvent == null
            ? null
            : MapToResponse(auditEvent);
    }

    //Retrieve a paginated list of audit events with optional filters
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
        //first build a query and perform further filters, pagination on AuditEvents table
        var query = _context.AuditEvents
            .AsNoTracking()
            .AsQueryable();

        //checks whether to fetch the archieved records
        if (!includeArchived ?? false)
        {
            query = query.Where(e =>
                !_context.AuditEventArchives.Any(a =>
                    a.SequenceNumber == e.SequenceNumber));
        }

        /**
         * filters the data based on the filters as a part of the input request
         */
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

        //Apply pagination
        var auditEvents = await query
            .OrderBy(e => e.SequenceNumber)
            .Skip((pageNumber - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync();

        //return the data in a required response format
        return auditEvents.Select(MapToResponse).ToList();
    }

    //Archive audit events before a specified cutoff date
    public async Task<int> ArchiveBeforeAsync(DateTime cutoffUtc,string archivedBy,string reason)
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

    public async Task<int> ArchiveByRetentionPolicyAsync(
    string archivedBy,
    string reason)
    {
        int retentionDays = _configuration.GetValue<int>(
            "RetentionPolicy:RetentionDays");

        if (retentionDays <= 0)
        {
            throw new InvalidOperationException(
                "RetentionDays must be greater than zero.");
        }

        DateTime cutoffUtc = DateTime.UtcNow.AddDays(-retentionDays);

        return await ArchiveBeforeAsync(
            cutoffUtc,
            archivedBy,
            reason);
    }

    //Redact specific fields in an audit event's JSON payload
    //here we preserve of the original audit payload and original record hash.
    public async Task<RedactedAuditPayloadResponse?> RedactPayloadAsync(long sequenceNumber,List<string> jsonPaths,string redactedBy,string reason)
    {
        //check the jsonPaths
        if (jsonPaths == null || jsonPaths.Count == 0)
            throw new ArgumentException("At least one JSON path is required.");

        //check whether jsonpath are null/whitespace or having duplicate data
        if (jsonPaths.Any(string.IsNullOrWhiteSpace) ||
            jsonPaths.Distinct(StringComparer.Ordinal).Count() != jsonPaths.Count)
            throw new ArgumentException("JSON paths must be non-empty and unique.");

        //check whether redactedBy contains Null/whitespace or having length >100
        if (string.IsNullOrWhiteSpace(redactedBy) || redactedBy.Length > 100)
            throw new ArgumentException("Invalid redactedBy value.");

        //check whether reason contains Null/whitespace or having length >1000
        if (string.IsNullOrWhiteSpace(reason) || reason.Length > 1000)
            throw new ArgumentException("Invalid redaction reason.");

        //fetch the record matching with request sequence number
        var auditEvent = await _context.AuditEvents
            .AsNoTracking()
            .FirstOrDefaultAsync(e => e.SequenceNumber == sequenceNumber);

        //if the table does not contain matching record , return null
        if (auditEvent == null)
            return null;

        // Get previous redaction records for this audit event.
        var existingRedactions = await _context.AuditEventRedactions
            .Where(r => r.SequenceNumber == sequenceNumber)
            .OrderByDescending(r => r.RedactedAtUtc)
            .ToListAsync();

        // Collect all JSON paths that have already been redacted.
        var alreadyRedactedPaths = existingRedactions
            .SelectMany(r =>
                JsonSerializer.Deserialize<List<string>>(
                    r.RedactedJsonPathsJson) ?? new List<string>())
            .ToHashSet(StringComparer.Ordinal);

        // Check whether the request contains an already-redacted path.
        var duplicatePaths = jsonPaths
            .Where(path => alreadyRedactedPaths.Contains(path))
            .ToList();

        if (duplicatePaths.Count > 0)
        {
            throw new InvalidOperationException(
                $"These JSON paths are already redacted: {string.Join(", ", duplicatePaths)}");
        }

        //variable to store JSONNode
        JsonNode? payload;

        try
        {
            //store the parsed JSON of the matched record (JSON payload parsing)
            payload = JsonNode.Parse(auditEvent.PayloadJson);
        }
        catch (JsonException)
        {
            throw new InvalidOperationException(
                "The stored audit payload is not valid JSON.");
        }
        
        //check whether parsed JSON is a JSONObject
        if (payload is not JsonObject root)
        {
            throw new InvalidOperationException(
                "Redaction requires a JSON object payload.");
        }

        //iterate over the jsonpaths and Nested JSON-path support.
        foreach (var path in jsonPaths)
        {
            var parts = path.Split('.');

            if (parts.Any(string.IsNullOrWhiteSpace))
                throw new ArgumentException($"Invalid JSON path: {path}");

            JsonObject current = root;

            for (int i = 0; i < parts.Length - 1; i++)
            {
                //Validation of JSON paths.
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
            //Replacement of selected values with [REDACTED].
            current[propertyName] = JsonValue.Create("[REDACTED]");
        }

        string redactedPayloadJson = root.ToJsonString();

        string redactedPathsJson = JsonSerializer.Serialize(jsonPaths);

        DateTime redactedAtUtc = DateTime.UtcNow;

        //SHA-256 redaction hash.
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

    // Export the complete audit log as a bundle with manifest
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
            GeneratedAtUtc = exportedAtUtc,
            PublicKeyId = _signingKeyId
        };

        var bundle = new AuditExportBundle
        {
            Payload = payload,
            Manifest = manifest
        };
        bundle.Signature = _signingService.SignManifest(manifest);
        await transaction.CommitAsync();

        return JsonSerializer.SerializeToUtf8Bytes(bundle);
    }


    // Verify the integrity of an exported audit bundle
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
        bool signatureValid;

        try
        {
            signatureValid = _signingService.VerifyManifest(
                bundle.Manifest,
                bundle.Signature);
        }
        catch (FormatException)
        {
            signatureValid = false;
        }

        if (!signatureValid)
        {
            return Task.FromResult(new AuditExportVerificationResponse
            {
                IsValid = false,
                PayloadHashValid = false,
                ChainValid = false,
                RedactionsValid = false,
                VerifiedRecords = 0,
                Message = "Export bundle digital signature verification failed."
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

    // Generate compliance access report
    public async Task<ComplianceAccessReportResponse> GetComplianceAccessReportAsync(
        ComplianceAccessReportRequest request)
    {
        if (request == null)
            throw new ArgumentNullException(nameof(request));

        if (request.FromUtc.HasValue &&
            request.ToUtc.HasValue &&
            request.FromUtc.Value > request.ToUtc.Value)
        {
            throw new ArgumentException(
                "FromUtc cannot be later than ToUtc.");
        }

        if (request.PageNumber < 1)
            throw new ArgumentException("PageNumber must be greater than zero.");

        if (request.PageSize < 1 || request.PageSize > 100)
            throw new ArgumentException("PageSize must be between 1 and 100.");

        // Include archived events because compliance reports
        // must cover the complete audit history.
        var auditEvents = await _context.AuditEvents
            .AsNoTracking()
            .Where(e => e.ResourceType == "ClientAccount")
            .Where(e =>
                e.EventType == "ClientAccountAccessGranted" ||
                e.EventType == "ClientAccountAccessDenied")
            .Where(e => !request.FromUtc.HasValue ||
                        e.TimestampUtc >= request.FromUtc.Value)
            .Where(e => !request.ToUtc.HasValue ||
                        e.TimestampUtc <= request.ToUtc.Value)
            .Where(e => string.IsNullOrWhiteSpace(request.ActorId) ||
                        e.ActorId == request.ActorId)
            .Where(e => string.IsNullOrWhiteSpace(request.AccountId) ||
                        e.ResourceId == request.AccountId)
            .OrderByDescending(e => e.TimestampUtc)
            .ToListAsync();

        // Operation and outcome are stored inside the JSON payload.
        var filteredEvents = auditEvents.Where(e =>
        {
            using var document = JsonDocument.Parse(e.PayloadJson);

            JsonElement payload = document.RootElement;

            string operation = payload.TryGetProperty(
                "Operation", out var operationValue)
                ? operationValue.GetString() ?? string.Empty
                : string.Empty;

            string outcome = payload.TryGetProperty(
                "Outcome", out var outcomeValue)
                ? outcomeValue.GetString() ?? string.Empty
                : string.Empty;

            bool operationMatches =
                string.IsNullOrWhiteSpace(request.Operation) ||
                operation == request.Operation;

            bool outcomeMatches =
                string.IsNullOrWhiteSpace(request.Outcome) ||
                outcome == request.Outcome;

            return operationMatches && outcomeMatches;
        }).ToList();

        int totalRecords = filteredEvents.Count;

        var pagedRecords = filteredEvents
            .Skip((request.PageNumber - 1) * request.PageSize)
            .Take(request.PageSize)
            .Select(MapToResponse)
            .ToList();

        return new ComplianceAccessReportResponse
        {
            TotalRecords = totalRecords,
            PageNumber = request.PageNumber,
            PageSize = request.PageSize,
            Records = pagedRecords
        };
    }

    //Verify the integrity of the audit chain in the database
    public async Task<AuditVerificationResponse> VerifyAsync()
    {
        //get all the available auditevents
        var auditEvents = await _context.AuditEvents
            .AsNoTracking()
            .OrderBy(e => e.SequenceNumber)
            .ToListAsync();

        //By default start with gensis hash
        string expectedPreviousHash = new string('0', 64);

        //Default sequence number as 1
        long expectedSequenceNumber = 1;

        //default verified accounts to 0
        long verifiedRecords = 0;

        //iterate through the auditrecords
        foreach (var auditEvent in auditEvents)
        {
            /**
             * here its check any mismatch with existing record sequence number
             * if any user with valid permission updates the sequence number 
             * we detect and report with detail description
             */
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

            /**
             * here its check whether any existing record's previoushash is tampered 
             * if it detects a mistach in the hash , we return the response with tamper details
             * */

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

            /**
             * here if any existing audit record content gets updated like payloadjson
             * it compare's current record hash with updated hash(with updated content)
             * if mismatch occurs in the hash , it returns the response with details
             */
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

        //else, if there is no tamper detected , we return the audit chain verification is successfull
        return new AuditVerificationResponse
        {
            IsValid = true,
            Message = "Audit chain verification successful. No integrity violations found.",
            VerifiedRecords = verifiedRecords
        };
    }

    // Map an AuditEvent entity to an AuditEventResponse DTO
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