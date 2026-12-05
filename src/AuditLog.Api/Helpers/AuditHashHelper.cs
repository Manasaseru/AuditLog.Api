
using System.Security.Cryptography;
using System.Text;

namespace AuditLog.Api.Helpers;

public static class AuditHashHelper
{
    public static string ComputeHash(
        long sequenceNumber,
        string eventType,
        string actorId,
        string resourceType,
        string resourceId,
        string payloadJson,
        DateTime timestampUtc,
        string previousHash)
    {
        timestampUtc = DateTime.SpecifyKind(
            timestampUtc,
            DateTimeKind.Utc);

        using var stream = new MemoryStream();

        using (var writer = new BinaryWriter(
            stream,
            Encoding.UTF8,
            leaveOpen: true))
        {
            writer.Write(sequenceNumber);
            writer.Write(eventType);
            writer.Write(actorId);
            writer.Write(resourceType);
            writer.Write(resourceId);
            writer.Write(payloadJson);
            writer.Write(timestampUtc.Ticks);
            writer.Write(previousHash);
        }

        byte[] hashBytes = SHA256.HashData(stream.ToArray());

        return Convert.ToHexString(hashBytes);
    }

    public static string ComputeRedactionHash(
    long sequenceNumber,
    string originalRecordHash,
    string redactedPayloadJson,
    string redactedJsonPathsJson,
    DateTime redactedAtUtc,
    string redactedBy,
    string reason)
    {
        redactedAtUtc = DateTime.SpecifyKind(
            redactedAtUtc,
            DateTimeKind.Utc);

        using var stream = new MemoryStream();

        using (var writer = new BinaryWriter(
            stream,
            Encoding.UTF8,
            leaveOpen: true))
        {
            writer.Write(sequenceNumber);
            writer.Write(originalRecordHash);
            writer.Write(redactedPayloadJson);
            writer.Write(redactedJsonPathsJson);
            writer.Write(redactedAtUtc.Ticks);
            writer.Write(redactedBy);
            writer.Write(reason);
        }

        byte[] hashBytes = SHA256.HashData(stream.ToArray());

        return Convert.ToHexString(hashBytes);
    }
}
