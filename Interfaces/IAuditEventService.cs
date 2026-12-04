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
     DateTime? to);

    Task<AuditVerificationResponse> VerifyAsync();
}
