using AuditLog.Api.Helpers;

namespace AuditLog.Api.Tests.Helpers;

public class AuditHashHelperTests
{
    [Fact]
    public void ComputeHash_ShouldReturnSameHash_ForSameInput()
    {
        // Arrange
        var timestamp = new DateTime(
            2026, 12, 4, 17, 23, 12,
            DateTimeKind.Utc);

        // Act
        var hash1 = AuditHashHelper.ComputeHash(
            1,
            "EmployeeCreated",
            "user-123",
            "Employee",
            "EMP-001",
            "{\"name\":\"John Doe\"}",
            timestamp,
            new string('0', 64));

        var hash2 = AuditHashHelper.ComputeHash(
            1,
            "EmployeeCreated",
            "user-123",
            "Employee",
            "EMP-001",
            "{\"name\":\"John Doe\"}",
            timestamp,
            new string('0', 64));

        // Assert
        Assert.Equal(hash1, hash2);
        Assert.Equal(64, hash1.Length);
    }

    [Fact]
    public void ComputeHash_ShouldReturnDifferentHash_WhenEventDataChanges()
    {
        var timestamp = new DateTime(
            2026, 12, 4, 17, 23, 12,
            DateTimeKind.Utc);

        var originalHash = AuditHashHelper.ComputeHash(
            1,
            "EmployeeCreated",
            "user-123",
            "Employee",
            "EMP-001",
            "{\"name\":\"John Doe\"}",
            timestamp,
            new string('0', 64));

        var modifiedHash = AuditHashHelper.ComputeHash(
            1,
            "EmployeeCreated",
            "tampered-user",
            "Employee",
            "EMP-001",
            "{\"name\":\"John Doe\"}",
            timestamp,
            new string('0', 64));

        Assert.NotEqual(originalHash, modifiedHash);
    }

    [Fact]
    public void ComputeHash_ShouldHandleDelimiterCharactersInFields()
    {
        var timestamp = new DateTime(
            2026, 12, 4, 17, 23, 12,
            DateTimeKind.Utc);

        var hash1 = AuditHashHelper.ComputeHash(
            1, "Employee|Created", "user-123",
            "Employee", "EMP-001", "{}",
            timestamp, new string('0', 64));

        var hash2 = AuditHashHelper.ComputeHash(
            1, "Employee", "Created|user-123",
            "Employee", "EMP-001", "{}",
            timestamp, new string('0', 64));

        Assert.NotEqual(hash1, hash2);
    }
}