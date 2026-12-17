
using AuditLog.Api.DTOs;

namespace AuditLog.Api.Interfaces;

public interface IAuditExportSigningService
{
    string KeyId { get; }

    string SignManifest(AuditExportManifest manifest);

    bool VerifyManifest(
        AuditExportManifest manifest,
        string signatureBase64);
}
