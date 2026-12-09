
using AuditLog.Api.Models;

namespace AuditLog.Api.DTOs;

public class AuditExportBundle
{
    public AuditExportPayload Payload { get; set; } = new();

    public AuditExportManifest Manifest { get; set; } = new();

    public string Signature { get; set; } = string.Empty;
}

public class AuditExportPayload
{
    public int SchemaVersion { get; set; } = 1;

    public DateTime ExportedAtUtc { get; set; }

    public List<AuditEventResponse> AuditEvents { get; set; } = new();

    public List<AuditEventArchive> Archives { get; set; } = new();

    public List<AuditEventRedaction> Redactions { get; set; } = new();
}

public class AuditExportManifest
{
    public string HashAlgorithm { get; set; } = "SHA-256";

    public bool ChainVerified { get; set; }

    public long RecordCount { get; set; }

    public long ArchivedRecordCount { get; set; }

    public long RedactionCount { get; set; }

    public string GenesisHash { get; set; } = string.Empty;

    public string FinalRecordHash { get; set; } = string.Empty;

    public string PayloadSha256 { get; set; } = string.Empty;

    public DateTime GeneratedAtUtc { get; set; }

    public string PublicKeyId { get; set; } = string.Empty;
}
