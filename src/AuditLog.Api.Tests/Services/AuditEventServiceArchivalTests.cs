
using AuditLog.Api.Data;
using AuditLog.Api.Helpers;
using AuditLog.Api.Interfaces;
using AuditLog.Api.Models;
using AuditLog.Api.Services;
using AuditLog.Api.Tests.Helpers;
using Microsoft.Extensions.Configuration;

namespace AuditLog.Api.Tests.Services;

public class AuditEventServiceArchivalTests
{
    [Fact]
    public async Task ArchiveBeforeAsync_ShouldArchiveEligibleRecords_AndPreserveChain()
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

        var cutoffUtc = new DateTime(
            2026, 12, 4, 17, 30, 0,
            DateTimeKind.Utc);

        // Act
        int archivedCount = await service.ArchiveBeforeAsync(
            cutoffUtc,
            "compliance-admin",
            "Retention policy test");

        // Assert: Two records should be archived.
        Assert.Equal(2, archivedCount);

        var archiveEntries = context.AuditEventArchives
            .OrderBy(a => a.SequenceNumber)
            .ToList();

        Assert.Equal(2, archiveEntries.Count);
        Assert.Equal(1, archiveEntries[0].SequenceNumber);
        Assert.Equal(2, archiveEntries[1].SequenceNumber);

        // Normal query must exclude archived records.
        var normalRecords = await service.GetAllAsync(
            1, 10, null, null, null, null,
            null, null, false);

        Assert.Equal(2, normalRecords.Count);
        Assert.Equal(3, normalRecords[0].SequenceNumber);
        Assert.Equal(4, normalRecords[1].SequenceNumber);

        // Including archived records must return all four.
        var allRecords = await service.GetAllAsync(
            1, 10, null, null, null, null,
            null, null, true);

        Assert.Equal(4, allRecords.Count);

        // Verify that archival did not break the original chain.
        var verification = await service.VerifyAsync();

        Assert.True(verification.IsValid);
        Assert.Equal(4, verification.VerifiedRecords);
    }

    [Fact]
    public async Task ArchiveBeforeAsync_ShouldNotCreateDuplicateEntries()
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

        var cutoffUtc = new DateTime(
            2026, 12, 4, 17, 30, 0,
            DateTimeKind.Utc);

        // Act
        int firstCount = await service.ArchiveBeforeAsync(
            cutoffUtc,
            "compliance-admin",
            "First archival");

        int secondCount = await service.ArchiveBeforeAsync(
            cutoffUtc,
            "compliance-admin",
            "Second archival");

        // Assert
        Assert.Equal(2, firstCount);
        Assert.Equal(0, secondCount);
        Assert.Equal(2, context.AuditEventArchives.Count());

        var verification = await service.VerifyAsync();

        Assert.True(verification.IsValid);
    }

    private static async Task SeedEventsAsync(
        AuditLogDbContext context)
    {
        string previousHash = new string('0', 64);

        var timestamps = new[]
        {
            new DateTime(2026, 12, 4, 17, 23, 12, DateTimeKind.Utc),
            new DateTime(2026, 12, 4, 17, 29, 23, DateTimeKind.Utc),
            new DateTime(2026, 12, 4, 17, 31, 6, DateTimeKind.Utc),
            new DateTime(2026, 12, 4, 19, 2, 33, DateTimeKind.Utc)
        };

        for (int i = 0; i < timestamps.Length; i++)
        {
            long sequenceNumber = i + 1;

            string eventType = "EmployeeUpdated";
            string actorId = $"user-{sequenceNumber}";
            string resourceType = "Employee";
            string resourceId = $"EMP-{sequenceNumber:D3}";

            string payloadJson =
                $"{{\"name\":\"Employee {sequenceNumber}\",\"email\":\"user{sequenceNumber}@example.com\",\"source\":\"portal\"}}";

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
