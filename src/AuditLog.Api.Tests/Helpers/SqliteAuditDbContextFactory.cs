
using AuditLog.Api.Data;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace AuditLog.Api.Tests.Helpers;

public sealed class SqliteAuditDbContextFactory : IAsyncDisposable
{
    private readonly SqliteConnection _connection;

    public AuditLogDbContext Context { get; }

    private SqliteAuditDbContextFactory(
        SqliteConnection connection,
        AuditLogDbContext context)
    {
        _connection = connection;
        Context = context;
    }

    public static async Task<SqliteAuditDbContextFactory> CreateAsync()
    {
        var connection = new SqliteConnection(
            "Data Source=:memory:");

        await connection.OpenAsync();

        var options = new DbContextOptionsBuilder<AuditLogDbContext>()
            .UseSqlite(connection)
            .Options;

        var context = new AuditLogDbContext(options);

        await context.Database.EnsureCreatedAsync();

        return new SqliteAuditDbContextFactory(
            connection,
            context);
    }

    public async ValueTask DisposeAsync()
    {
        await Context.DisposeAsync();
        await _connection.DisposeAsync();
    }
}
