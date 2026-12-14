using ReelNest.Api.Host;

namespace ReelNest.Api.Tests.Host;

/// <summary>R87 as a plain rule: what to do with the database files from before the rename.</summary>
public sealed class AppDatabaseMoveTests
{
    private const string Old = "/data/udownload.db";
    private const string New = "/data/reelnest.db";

    private static AppDatabaseMove Plan(params string[] files) => AppDatabaseMove.Plan(Old, New, files.Contains);

    [Fact]
    public void NoOldDatabase_DoesNothing()
    {
        Assert.Equal(AppDatabaseMove.Nothing, Plan());
        Assert.Equal(AppDatabaseMove.Nothing, Plan(New, New + "-wal"));
    }

    [Fact]
    public void OnlyTheOldDatabase_IsMoved()
    {
        var plan = Plan(Old);

        Assert.True(plan.Move);
        Assert.False(plan.KeepBoth);
        Assert.Empty(plan.Delete);
    }

    [Fact]
    public void StaleFilesOfTheNewName_AreDeletedFirst()
    {
        var plan = Plan(Old, New + "-wal", New + "-journal");

        Assert.True(plan.Move);
        Assert.Equal([New + "-wal", New + "-journal"], plan.Delete);
    }

    [Fact]
    public void BothDatabases_KeepBoth()
    {
        var plan = Plan(Old, New, New + "-wal");

        Assert.True(plan.KeepBoth);
        Assert.False(plan.Move);
        Assert.Empty(plan.Delete);
    }
}
