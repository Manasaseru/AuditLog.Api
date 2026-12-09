using AuditLog.Api.DTOs;

namespace AuditLog.Api.Interfaces;

public interface IAuditEventService 
{
    Task<AuditEventResponse> CreateAsync(CreateAuditEventRequest request);

    Task<AuditEventResponse?> GetByIdAsync(long id);

    Task<List<AuditEventResponse>> GetAllAsync(
     int pageNumber,
     int pageSize,
     string? actorId,
     string? eventType,
     string? resourceId,
     string? resourceType,
     DateTime? from,
     DateTime? to,
     bool? includeArchived);

    Task<AuditVerificationResponse> VerifyAsync();

    // Scenario B - Retention and archival
    Task<int> ArchiveBeforeAsync(
        DateTime cutoffUtc,
        string archivedBy,
        string reason);

    Task<int> ArchiveByRetentionPolicyAsync(
    string archivedBy,
    string reason);

    // Scenario B - Structured payload redaction
    Task<RedactedAuditPayloadResponse?> RedactPayloadAsync(
    long sequenceNumber,
    List<string> jsonPaths,
    string redactedBy,
    string reason);

    // Scenario B - Complete verifiable export
    Task<byte[]> ExportBundleAsync();

    Task<AuditExportVerificationResponse> VerifyExportBundleAsync(
    AuditExportBundle bundle);


    // Scenario C - Client account access recording
    Task<AuditEventResponse> RecordClientAccountAccessAsync(
        CreateClientAccountAccessRequest request);

    // Scenario C - Compliance access reporting
    Task<ComplianceAccessReportResponse> GetComplianceAccessReportAsync(
        ComplianceAccessReportRequest request);
}
