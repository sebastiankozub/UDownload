using ReelNest.Api.Profiles;

namespace ReelNest.Api.Tests.Profiles;

/// <summary>R44, R45, R47: the rules over one user's profiles.</summary>
public sealed class UserProfilesTests
{
    private static readonly Guid User = Guid.NewGuid();
    private static readonly DateTime Now = new(2026, 12, 9, 12, 0, 0, DateTimeKind.Utc);

    /// <summary>A user with profiles of these names, oldest first.</summary>
    private static UserProfiles With(params string[] names)
    {
        var profiles = new UserProfiles(User, []);
        foreach (var name in names)
            profiles.Add(ProfileName.Parse(name), Now);
        return profiles;
    }

    private static string[] Names(UserProfiles profiles) => profiles.All.Select(profile => profile.Name).ToArray();

    [Fact]
    public void Current_IsThePreferredProfile_WhenTheUserHasIt()
    {
        var all = With("Default", "Kids", "Music").All;

        var profiles = new UserProfiles(User, all, preferredId: all[1].Id);

        Assert.Equal("Kids", profiles.Current.Name);
    }

    [Fact]
    public void Current_IsTheOldest_WhenThePreferredProfileIsUnknownOrNotGiven()
    {
        var all = With("Default", "Kids", "Music").All;
        var deleted = all[2].Id;
        var left = new UserProfiles(User, all.Take(2), preferredId: deleted);

        Assert.Equal("Default", left.Current.Name);
        Assert.Equal("Default", new UserProfiles(User, all, preferredId: Guid.NewGuid()).Current.Name);
        Assert.Equal("Default", new UserProfiles(User, all, preferredId: null).Current.Name);
    }

    [Fact]
    public void Add_TheSameNameInAnotherCase_IsRefused()
    {
        var profiles = With("Default", "Kids");

        var refused = Assert.Throws<ProfileRefused>(() => profiles.Add(ProfileName.Parse("kids"), Now));

        Assert.Equal(ProfileRefusal.DuplicateName, refused.Reason);
        Assert.Equal("There is already a profile named Kids", refused.Message);
        Assert.Equal(["Default", "Kids"], Names(profiles));
    }

    [Fact]
    public void Add_ANewName_GoesLast()
    {
        var profiles = With("Default", "Kids");

        var added = profiles.Add(ProfileName.Parse("Music"), Now);

        Assert.Equal(["Default", "Kids", "Music"], Names(profiles));
        Assert.Equal(User, added.UserId);
        Assert.True(added.CreatedAt > profiles.All[1].CreatedAt);
    }

    [Fact]
    public void Rename_ToAnotherProfilesName_IsRefused()
    {
        var profiles = With("Default", "Kids");

        var refused = Assert.Throws<ProfileRefused>(() => profiles.Rename(profiles.All[1].Id, ProfileName.Parse("default")));

        Assert.Equal(ProfileRefusal.DuplicateName, refused.Reason);
        Assert.Equal("There is already a profile named Default", refused.Message);
        Assert.Equal(["Default", "Kids"], Names(profiles));
    }

    [Fact]
    public void Rename_ToItsOwnNameInAnotherCase_IsAccepted()
    {
        var profiles = With("Default", "Kids");

        var renamed = profiles.Rename(profiles.All[1].Id, ProfileName.Parse("KIDS"));

        Assert.NotNull(renamed);
        Assert.Equal(["Default", "KIDS"], Names(profiles));
    }

    [Fact]
    public void Rename_AnUnknownProfile_FindsNothing()
    {
        Assert.Null(With("Default").Rename(Guid.NewGuid(), ProfileName.Parse("Kids")));
    }

    [Fact]
    public void Remove_TheOldest_MakesTheNextCurrent()
    {
        var profiles = With("Default", "Kids");
        Assert.Equal("Default", profiles.Current.Name);

        var removed = profiles.Remove(profiles.Current.Id);

        Assert.Equal("Default", removed?.Name);
        Assert.Equal("Kids", profiles.Current.Name);
    }

    [Fact]
    public void Remove_TheLastProfile_IsRefused()
    {
        var profiles = With("Kids");

        var refused = Assert.Throws<ProfileRefused>(() => profiles.Remove(profiles.Current.Id));

        Assert.Equal(ProfileRefusal.LastProfile, refused.Reason);
        Assert.Equal("The last profile cannot be deleted", refused.Message);
        Assert.Equal(["Kids"], Names(profiles));
    }

    [Fact]
    public void Remove_AnUnknownProfile_FindsNothing()
    {
        Assert.Null(With("Default", "Kids").Remove(Guid.NewGuid()));
    }
}
