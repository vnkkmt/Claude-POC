using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using TaskFlow.Infrastructure.Persistence;
using TaskFlow.Infrastructure.Persistence.Interceptors;

namespace TaskFlow.Application.Tests.Common;

/// <summary>SQLite in-memory: relational semantics (unique indexes) without Docker.</summary>
public sealed class TestDbContextFactory : IDisposable
{
    private readonly SqliteConnection _connection = new("DataSource=:memory:");

    public TestDbContextFactory() => _connection.Open();

    public TaskFlowDbContext Create()
    {
        // Same audit interceptor as production, so CreatedAt/UpdatedAt behave the same in tests.
        var options = new DbContextOptionsBuilder<TaskFlowDbContext>()
            .UseSqlite(_connection)
            .AddInterceptors(new AuditableEntityInterceptor(TimeProvider.System))
            .Options;
        var db = new TaskFlowDbContext(options);
        db.Database.EnsureCreated();
        return db;
    }

    public void Dispose() => _connection.Dispose();
}
