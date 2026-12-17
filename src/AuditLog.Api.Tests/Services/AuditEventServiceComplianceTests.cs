using AuditLog.Api.DTOs;
using AuditLog.Api.Interfaces;
using AuditLog.Api.Services;
using AuditLog.Api.Tests.Helpers;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using System.Text.Json;
using Xunit;

namespace AuditLog.Api.Tests.Services;

public class AuditEventServiceComplianceTests
{
    [Fact]
    public async Task RecordClientAccountAccessAsync_GrantedAccess_CreatesAuditEvent()
    {
        await using var factory =
            await SqliteAuditDbContextFactory.CreateAsync();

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
            factory.Context,
            configuration,
            signingService);

        var request = new CreateClientAccountAccessRequest
        {
            ActorId = "employee-101",
            AccountId = "CLIENT-5001",
            Operation = "View",
            Outcome = "Granted",
            ApplicationName = "ClientPortal",
            CorrelationId = "CORR-1001",
            Reason = "Authorized access"
        };

        var result =
            await service.RecordClientAccountAccessAsync(request);

        Assert.Equal("ClientAccountAccessGranted", result.EventType);
        Assert.Equal("employee-101", result.ActorId);
        Assert.Equal("CLIENT-5001", result.ResourceId);
        Assert.Equal(1, result.SequenceNumber);
        Assert.Equal(64, result.RecordHash.Length);
    }

    [Fact]
    public async Task RecordClientAccountAccessAsync_DeniedAccess_CreatesDeniedEvent()
    {
        await using var factory =
            await SqliteAuditDbContextFactory.CreateAsync();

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
            factory.Context,
            configuration,
            signingService);

        var request = new CreateClientAccountAccessRequest
        {
            ActorId = "employee-102",
            AccountId = "CLIENT-5002",
            Operation = "Export",
            Outcome = "Denied",
            Reason = "Insufficient permissions"
        };

        var result =
            await service.RecordClientAccountAccessAsync(request);

        Assert.Equal("ClientAccountAccessDenied", result.EventType);
        Assert.Equal("employee-102", result.ActorId);
        Assert.Equal("CLIENT-5002", result.ResourceId);
    }

    [Fact]
    public async Task GetComplianceAccessReportAsync_FiltersByActorAndAccount()
    {
        await using var factory =
            await SqliteAuditDbContextFactory.CreateAsync();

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
            factory.Context,
            configuration,
            signingService);

        await service.RecordClientAccountAccessAsync(
            new CreateClientAccountAccessRequest
            {
                ActorId = "employee-101",
                AccountId = "CLIENT-5001",
                Operation = "View",
                Outcome = "Granted"
            });

        await service.RecordClientAccountAccessAsync(
            new CreateClientAccountAccessRequest
            {
                ActorId = "employee-102",
                AccountId = "CLIENT-5002",
                Operation = "Export",
                Outcome = "Denied"
            });

        var result = await service.GetComplianceAccessReportAsync(
            new ComplianceAccessReportRequest
            {
                ActorId = "employee-101",
                AccountId = "CLIENT-5001"
            });

        Assert.Equal(1, result.TotalRecords);
        Assert.Single(result.Records);
        Assert.Equal("employee-101", result.Records[0].ActorId);
    }

    [Fact]
    public async Task GetComplianceAccessReportAsync_FiltersByOperationAndOutcome()
    {
        await using var factory =
            await SqliteAuditDbContextFactory.CreateAsync();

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
            factory.Context,
            configuration,
            signingService);

        await service.RecordClientAccountAccessAsync(
            new CreateClientAccountAccessRequest
            {
                ActorId = "employee-101",
                AccountId = "CLIENT-5001",
                Operation = "View",
                Outcome = "Granted"
            });

        await service.RecordClientAccountAccessAsync(
            new CreateClientAccountAccessRequest
            {
                ActorId = "employee-102",
                AccountId = "CLIENT-5002",
                Operation = "Export",
                Outcome = "Denied"
            });

        var result = await service.GetComplianceAccessReportAsync(
            new ComplianceAccessReportRequest
            {
                Operation = "Export",
                Outcome = "Denied"
            });

        Assert.Equal(1, result.TotalRecords);
        Assert.Equal("ClientAccountAccessDenied",
            result.Records[0].EventType);
    }

    [Fact]
    public async Task GetComplianceAccessReportAsync_AppliesPagination()
    {
        await using var factory =
            await SqliteAuditDbContextFactory.CreateAsync();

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
            factory.Context,
            configuration,
            signingService);

        for (int i = 1; i <= 3; i++)
        {
            await service.RecordClientAccountAccessAsync(
                new CreateClientAccountAccessRequest
                {
                    ActorId = $"employee-{i}",
                    AccountId = $"CLIENT-{i}",
                    Operation = "View",
                    Outcome = "Granted"
                });
        }

        var result = await service.GetComplianceAccessReportAsync(
            new ComplianceAccessReportRequest
            {
                PageNumber = 1,
                PageSize = 2
            });

        Assert.Equal(3, result.TotalRecords);
        Assert.Equal(2, result.Records.Count);
    }

    [Fact]
    public async Task GetComplianceAccessReportAsync_FiltersByDateRange()
    {
        await using var factory =
            await SqliteAuditDbContextFactory.CreateAsync();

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
            factory.Context,
            configuration,
            signingService);

        await service.RecordClientAccountAccessAsync(
            new CreateClientAccountAccessRequest
            {
                ActorId = "employee-101",
                AccountId = "CLIENT-5001",
                Operation = "View",
                Outcome = "Granted"
            });

        var result = await service.GetComplianceAccessReportAsync(
            new ComplianceAccessReportRequest
            {
                FromUtc = DateTime.UtcNow.AddMinutes(-5),
                ToUtc = DateTime.UtcNow.AddMinutes(5)
            });

        Assert.Equal(1, result.TotalRecords);
    }
}