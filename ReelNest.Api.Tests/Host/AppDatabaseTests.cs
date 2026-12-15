using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using ReelNest.Api.Host;
using ReelNest.Api.Profiles;

namespace ReelNest.Api.Tests.Host;

/// <summary>R42: every table of the app database belongs to a module by its prefix.</summary>
public sealed class AppDatabaseTests
{
    [Fact]
    public void EveryTable_HasItsModulePrefix()
    {
        using var app = new TestApp();
        using var client = app.CreateClient();
        var prefixes = app.Services.GetServices<ModuleDatabase>().Select(module => module.Prefix).ToList();

        var tables = Tables(Path.Combine(app.DataFolder, "reelnest.db"));

        Assert.Contains("profiles_migrations", tables);
        Assert.Empty(tables.Where(table => !prefixes.Any(table.StartsWith)));
    }

    [Fact]
    public void Connections_ArePooledByDefault()
    {
        Assert.True(new SqliteConnectionStringBuilder(AppDatabase.ConnectionString(new StorageOptions())).Pooling);
    }

    [Fact]
    public void TestApi_DoesNotPoolConnections()
    {
        using var app = new TestApp();
        using var scope = app.Services.CreateScope();

        var connection = scope.ServiceProvider.GetRequiredService<ProfilesDbContext>().Database.GetConnectionString();

        Assert.False(new SqliteConnectionStringBuilder(connection).Pooling);
    }

    private static List<string> Tables(string file)
    {
        using var connection = new SqliteConnection($"Data Source={file};Pooling=False");
        connection.Open();
        using var command = connection.CreateCommand();
        command.CommandText = "SELECT name FROM sqlite_master WHERE type = 'table' AND name NOT LIKE 'sqlite_%'";
        using var reader = command.ExecuteReader();
        var names = new List<string>();
        while (reader.Read())
            names.Add(reader.GetString(0));
        return names;
    }
}
