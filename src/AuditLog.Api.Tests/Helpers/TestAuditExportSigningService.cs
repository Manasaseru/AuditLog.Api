
using AuditLog.Api.DTOs;
using AuditLog.Api.Interfaces;

namespace AuditLog.Api.Tests.Helpers;

public class TestAuditExportSigningService
    : IAuditExportSigningService
{
    private const string TestSignature = "TEST_SIGNATURE";

    public string KeyId => "test-key";

    public string SignManifest(AuditExportManifest manifest)
    {
        return TestSignature;
    }

    public bool VerifyManifest(
        AuditExportManifest manifest,
        string signatureBase64)
    {
        return signatureBase64 == TestSignature &&
               manifest.PublicKeyId == KeyId;
    }
}
