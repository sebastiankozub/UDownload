using System.Data;
using Microsoft.EntityFrameworkCore;
using ReelNest.Api.Profiles;

namespace ReelNest.Api.Tests;

/// <summary>Repository tests get a module's context on a migrated in-memory SQLite database (INFRA-3).</summary>
public sealed class TestDatabaseTests
{
    [Fact]
    public void ProfilesContext_IsMigrated()
    {
        using var database = TestDatabase.For<ProfilesDbContext>(ProfilesDbContext.Prefix);

        Assert.NotEmpty(database.Context.Database.GetAppliedMigrations());
        Assert.Empty(database.Context.Database.GetPendingMigrations());
    }

    [Fact]
    public void Dispose_ClosesTheDatabase()
    {
        var database = TestDatabase.For<ProfilesDbContext>(ProfilesDbContext.Prefix);
        var connection = database.Context.Database.GetDbConnection();

        database.Dispose();

        Assert.Equal(ConnectionState.Closed, connection.State);
    }
}
