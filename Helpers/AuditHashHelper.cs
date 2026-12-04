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

        string dataToHash = string.Join("|",
            sequenceNumber,
            eventType,
            actorId,
            resourceType,
            resourceId,
            payloadJson,
            timestampUtc.ToString("O"),
            previousHash);

        byte[] hashBytes = SHA256.HashData(
            Encoding.UTF8.GetBytes(dataToHash));

        return Convert.ToHexString(hashBytes);
    }
}