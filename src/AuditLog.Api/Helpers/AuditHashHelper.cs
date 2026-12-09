
using System.Security.Cryptography;
using System.Text;

namespace AuditLog.Api.Helpers;

public static class AuditHashHelper
{
    //Compute hash using SHA-256 for the record created using the meta data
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
        //defensive step to support if any different source with unspecified DateTime for consistent UTC format
        timestampUtc = DateTime.SpecifyKind(
            timestampUtc,
            DateTimeKind.Utc);

        // memorystream to store audit event fields as bytes in memory
        using var stream = new MemoryStream();

        //Take all audit event details and write them into stream in a binary format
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

        //use SHA256 to generate unique fixed length cryptographic hash from the audit event data
        byte[] hashBytes = SHA256.HashData(stream.ToArray());

        //return the converted hexadecimal string from byte array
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
