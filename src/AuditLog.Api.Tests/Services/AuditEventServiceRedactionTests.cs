
using AuditLog.Api.Helpers;
using AuditLog.Api.Interfaces;
using AuditLog.Api.Models;
using AuditLog.Api.Services;
using AuditLog.Api.Tests.Helpers;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using System.Text.Json;

namespace AuditLog.Api.Tests.Services;

public class AuditEventServiceRedactionTests
{
    [Fact]
    public async Task RedactPayloadAsync_ShouldRedactNestedProperty_AndPreserveOriginalEvent()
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

        var auditEvent = await SeedEventAsync(context);

        // Act
        var result = await service.RedactPayloadAsync(
            1,
            new List<string> { "customer.email" },
            "compliance-admin",
            "Personal data redaction test");

        // Assert: Redacted response
        Assert.NotNull(result);
        Assert.Equal(1, result.SequenceNumber);
        Assert.Equal(auditEvent.RecordHash, result.OriginalRecordHash);

        using var json = JsonDocument.Parse(result.RedactedPayloadJson);

        var customer = json.RootElement.GetProperty("customer");

        Assert.Equal(
            "[REDACTED]",
            customer.GetProperty("email").GetString());

        Assert.Equal(
            "Employee One",
            customer.GetProperty("name").GetString());

        // Original audit event must remain unchanged.
        var storedEvent = await context.AuditEvents
            .AsNoTracking()
            .SingleAsync(e => e.SequenceNumber == 1);

        Assert.Equal(auditEvent.PayloadJson, storedEvent.PayloadJson);
        Assert.Equal(auditEvent.RecordHash, storedEvent.RecordHash);

        // Redaction history must be stored separately.
        var redaction = await context.AuditEventRedactions
            .SingleAsync();

        Assert.Equal(1, redaction.SequenceNumber);
        Assert.Equal(auditEvent.RecordHash, redaction.OriginalRecordHash);
        Assert.Equal("compliance-admin", redaction.RedactedBy);
        Assert.Equal("Personal data redaction test", redaction.Reason);

        // Independently recalculate the redaction hash.
        string calculatedHash =
            AuditHashHelper.ComputeRedactionHash(
                redaction.SequenceNumber,
                redaction.OriginalRecordHash,
                redaction.RedactedPayloadJson,
                redaction.RedactedJsonPathsJson,
                redaction.RedactedAtUtc,
                redaction.RedactedBy,
                redaction.Reason);

        Assert.Equal(redaction.RedactionHash, calculatedHash);

        // Original audit chain must remain valid.
        var verification = await service.VerifyAsync();

        Assert.True(verification.IsValid);
        Assert.Equal(1, verification.VerifiedRecords);
    }

    [Fact]
    public async Task RedactPayloadAsync_ShouldRejectNonexistentJsonPath()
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

        await SeedEventAsync(context);

        // Act and assert
        await Assert.ThrowsAsync<ArgumentException>(() =>
            service.RedactPayloadAsync(
                1,
                new List<string> { "customer.phone" },
                "compliance-admin",
                "Testing invalid JSON path"));

        // No redaction record should be created.
        Assert.Empty(context.AuditEventRedactions);
    }

    [Fact]
    public async Task RedactPayloadAsync_ShouldRejectNonObjectJsonPayload()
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

        var auditEvent = await SeedEventAsync(context);

        auditEvent.PayloadJson = "\"this is not an object\"";

        auditEvent.RecordHash = AuditHashHelper.ComputeHash(
            auditEvent.SequenceNumber,
            auditEvent.EventType,
            auditEvent.ActorId,
            auditEvent.ResourceType,
            auditEvent.ResourceId,
            auditEvent.PayloadJson,
            auditEvent.TimestampUtc,
            auditEvent.PreviousHash);

        await context.SaveChangesAsync();

        // Act and assert
        await Assert.ThrowsAnyAsync<InvalidOperationException>(() =>
            service.RedactPayloadAsync(
                1,
                new List<string> { "customer.email" },
                "compliance-admin",
                "Testing non-object JSON"));

        Assert.Empty(context.AuditEventRedactions);
    }
    private static async Task<AuditEvent> SeedEventAsync(
        AuditLog.Api.Data.AuditLogDbContext context)
    {
        var timestamp = new DateTime(
            2026, 12, 4, 17, 23, 12,
            DateTimeKind.Utc);

        string payloadJson =
            "{\"customer\":{\"name\":\"Employee One\",\"email\":\"employee@example.com\"},\"status\":\"Active\"}";

        string previousHash = new string('0', 64);

        string recordHash = AuditHashHelper.ComputeHash(
            1,
            "EmployeeCreated",
            "user-123",
            "Employee",
            "EMP-001",
            payloadJson,
            timestamp,
            previousHash);

        var auditEvent = new AuditEvent
        {
            SequenceNumber = 1,
            EventType = "EmployeeCreated",
            ActorId = "user-123",
            ResourceType = "Employee",
            ResourceId = "EMP-001",
            PayloadJson = payloadJson,
            TimestampUtc = timestamp,
            PreviousHash = previousHash,
            RecordHash = recordHash
        };

        context.AuditEvents.Add(auditEvent);

        await context.SaveChangesAsync();

        return auditEvent;
    }
}
