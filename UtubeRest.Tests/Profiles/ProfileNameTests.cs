using UtubeRest.Profiles;

namespace UtubeRest.Tests.Profiles;

/// <summary>R44: a profile name is 1 to 40 characters after trimming spaces.</summary>
public sealed class ProfileNameTests
{
    [Fact]
    public void SurroundingSpaces_AreTrimmed()
    {
        Assert.Equal("Kids", ProfileName.Parse(" Kids ").Value);
    }

    [Fact]
    public void FortyCharacters_AreAccepted()
    {
        var name = new string('a', 40);

        Assert.Equal(name, ProfileName.Parse(name).Value);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("aaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaa")]
    public void EmptyOrTooLong_IsRefused(string? text)
    {
        var refused = Assert.Throws<ProfileRefused>(() => ProfileName.Parse(text));

        Assert.Equal(ProfileRefusal.InvalidName, refused.Reason);
        Assert.Equal("A profile name has 1 to 40 characters", refused.Message);
    }
}
