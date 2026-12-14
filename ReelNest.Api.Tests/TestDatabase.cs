using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using ReelNest.Api.Host;

namespace ReelNest.Api.Tests;

/// <summary>A module's context on its own in-memory SQLite database with the module's migrations applied, for repository tests.</summary>
public sealed class TestDatabase<TContext> : IDisposable where TContext : DbContext
{
    private readonly SqliteConnection _connection;

    internal TestDatabase(SqliteConnection connection, TContext context)
    {
        _connection = connection;
        Context = context;
    }

    public TContext Context { get; }

    public void Dispose()
    {
        Context.Dispose();
        _connection.Dispose();
    }
}

public static class TestDatabase
{
    public static TestDatabase<TContext> For<TContext>(string prefix) where TContext : DbContext
    {
        // The in-memory database lives as long as this open connection.
        var connection = new SqliteConnection("Data Source=:memory:");
        connection.Open();
        var options = new DbContextOptionsBuilder<TContext>()
            .UseModuleSqlite(connection, new ModuleDatabase(typeof(TContext), prefix))
            .Options;
        var context = (TContext)Activator.CreateInstance(typeof(TContext), options)!;
        context.Database.Migrate();
        return new TestDatabase<TContext>(connection, context);
    }
}
