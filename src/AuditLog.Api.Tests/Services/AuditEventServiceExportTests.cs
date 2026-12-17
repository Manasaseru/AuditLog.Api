
using AuditLog.Api.DTOs;
using AuditLog.Api.Helpers;
using AuditLog.Api.Interfaces;
using AuditLog.Api.Models;
using AuditLog.Api.Services;
using AuditLog.Api.Tests.Helpers;
using Microsoft.Extensions.Configuration;
using System.Text.Json;

namespace AuditLog.Api.Tests.Services;

public class AuditEventServiceExportTests
{
    [Fact]
    public async Task ExportBundleAsync_ShouldIncludeAllRecordsAndVerifySuccessfully()
    {
        // Arrange
        await using var database =
            await SqliteAuditDbContextFactory.CreateAsync();

        var context = database.Context;
        // Provide test configuration
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(
                new Dictionary<string, string?>
                {
                    ["RetentionPolicy:RetentionDays"] = "30",
                    ["AuditExportSigning:KeyId"] = "test-key-01"
                })
            .Build();

        // Use your existing fake signing service
        IAuditExportSigningService signingService =
            new TestAuditExportSigningService();

        // Create service with all required dependencies
        var service = new AuditEventService(
            context,
            configuration,
            signingService);

        await SeedEventsAsync(context);

        await service.ArchiveBeforeAsync(
            new DateTime(2026, 12, 4, 17, 25, 0, DateTimeKind.Utc),
            "compliance-admin",
            "Export integration test");

        await service.RedactPayloadAsync(
            2,
            new List<string> { "customer.email" },
            "compliance-admin",
            "Export redaction test");

        // Act
        byte[] exportBytes = await service.ExportBundleAsync();

        var bundle = JsonSerializer.Deserialize<AuditExportBundle>(
            exportBytes);

        // Assert
        Assert.NotNull(bundle);

        Assert.Equal(1, bundle.Payload.SchemaVersion);
        Assert.Equal(2, bundle.Payload.AuditEvents.Count);
        Assert.Single(bundle.Payload.Archives);
        Assert.Single(bundle.Payload.Redactions);

        Assert.True(bundle.Manifest.ChainVerified);
        Assert.Equal(2, bundle.Manifest.RecordCount);
        Assert.Equal(1, bundle.Manifest.ArchivedRecordCount);
        Assert.Equal(1, bundle.Manifest.RedactionCount);
        Assert.Equal(64, bundle.Manifest.PayloadSha256.Length);

        // Independently verify the exported bundle.
        var verification =
            await service.VerifyExportBundleAsync(bundle);

        Assert.True(verification.IsValid);
        Assert.True(verification.PayloadHashValid);
        Assert.True(verification.ChainValid);
        Assert.True(verification.RedactionsValid);
        Assert.Equal(2, verification.VerifiedRecords);
    }

    [Fact]
    public async Task VerifyExportBundleAsync_ShouldRejectTamperedAuditEvent()
    {
        // Arrange
        await using var database =
            await SqliteAuditDbContextFactory.CreateAsync();

        var context = database.Context;
        // Provide test configuration
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(
                new Dictionary<string, string?>
                {
                    ["RetentionPolicy:RetentionDays"] = "30",
                    ["AuditExportSigning:KeyId"] = "test-key-01"
                })
            .Build();

        // Use your existing fake signing service
        IAuditExportSigningService signingService =
            new TestAuditExportSigningService();

        // Create service with all required dependencies
        var service = new AuditEventService(
            context,
            configuration,
            signingService);

        await SeedEventsAsync(context);

        byte[] exportBytes = await service.ExportBundleAsync();

        var bundle = JsonSerializer.Deserialize<AuditExportBundle>(
            exportBytes);

        Assert.NotNull(bundle);

        // Tamper with the exported audit event.
        bundle.Payload.AuditEvents[0].ActorId = "tampered-user";

        // Act
        var verification =
            await service.VerifyExportBundleAsync(bundle);

        // Assert
        Assert.False(verification.IsValid);
        Assert.False(verification.PayloadHashValid);
        Assert.False(verification.ChainValid);
    }

    [Fact]
    public async Task VerifyExportBundleAsync_ShouldRejectTamperedRedaction()
    {
        // Arrange
        await using var database =
            await SqliteAuditDbContextFactory.CreateAsync();

        var context = database.Context;
        // Provide test configuration
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(
                new Dictionary<string, string?>
                {
                    ["RetentionPolicy:RetentionDays"] = "30",
                    ["AuditExportSigning:KeyId"] = "test-key-01"
                })
            .Build();

        // Use your existing fake signing service
        IAuditExportSigningService signingService =
            new TestAuditExportSigningService();

        // Create service with all required dependencies
        var service = new AuditEventService(
            context,
            configuration,
            signingService);

        await SeedEventsAsync(context);

        await service.RedactPayloadAsync(
            2,
            new List<string> { "customer.email" },
            "compliance-admin",
            "Redaction integrity test");

        byte[] exportBytes = await service.ExportBundleAsync();

        var bundle = JsonSerializer.Deserialize<AuditExportBundle>(
            exportBytes);

        Assert.NotNull(bundle);
        Assert.Single(bundle.Payload.Redactions);

        // Tamper with the redaction metadata.
        bundle.Payload.Redactions[0].RedactedBy = "tampered-user";

        // Act
        var verification =
            await service.VerifyExportBundleAsync(bundle);

        // Assert
        Assert.False(verification.IsValid);
        Assert.False(verification.PayloadHashValid);
        Assert.False(verification.RedactionsValid);
    }


    [Fact]
    public async Task ExportBundleAsync_ShouldRejectCorruptedAuditChain()
    {
        // Arrange
        await using var database =
            await SqliteAuditDbContextFactory.CreateAsync();

        var context = database.Context;
        // Provide test configuration
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(
                new Dictionary<string, string?>
                {
                    ["RetentionPolicy:RetentionDays"] = "30",
                    ["AuditExportSigning:KeyId"] = "test-key-01"
                })
            .Build();

        // Use your existing fake signing service
        IAuditExportSigningService signingService =
            new TestAuditExportSigningService();

        // Create service with all required dependencies
        var service = new AuditEventService(
            context,
            configuration,
            signingService);

        await SeedEventsAsync(context);

        // Simulate database tampering in the SQLite test database.
        var firstEvent = context.AuditEvents
            .OrderBy(e => e.SequenceNumber)
            .First();

        firstEvent.ActorId = "tampered-user";

        await context.SaveChangesAsync();

        // Act and assert
        await Assert.ThrowsAnyAsync<InvalidOperationException>(
            () => service.ExportBundleAsync());
    }

    private static async Task SeedEventsAsync(
        AuditLog.Api.Data.AuditLogDbContext context)
    {
        string previousHash = new string('0', 64);

        var timestamps = new[]
        {
            new DateTime(
                2026, 12, 4, 17, 23, 12,
                DateTimeKind.Utc),

            new DateTime(
                2026, 12, 4, 17, 29, 23,
                DateTimeKind.Utc)
        };

        for (int i = 0; i < timestamps.Length; i++)
        {
            long sequenceNumber = i + 1;

            string eventType = "EmployeeUpdated";
            string actorId = $"user-{sequenceNumber}";
            string resourceType = "Employee";
            string resourceId = $"EMP-{sequenceNumber:D3}";

            string payloadJson =
                $"{{\"customer\":{{\"name\":\"Employee {sequenceNumber}\",\"email\":\"user{sequenceNumber}@example.com\"}},\"status\":\"Active\"}}";

            string recordHash = AuditHashHelper.ComputeHash(
                sequenceNumber,
                eventType,
                actorId,
                resourceType,
                resourceId,
                payloadJson,
                timestamps[i],
                previousHash);

            context.AuditEvents.Add(new AuditEvent
            {
                SequenceNumber = sequenceNumber,
                EventType = eventType,
                ActorId = actorId,
                ResourceType = resourceType,
                ResourceId = resourceId,
                PayloadJson = payloadJson,
                TimestampUtc = timestamps[i],
                PreviousHash = previousHash,
                RecordHash = recordHash
            });

            previousHash = recordHash;
        }

        await context.SaveChangesAsync();
    }
}
