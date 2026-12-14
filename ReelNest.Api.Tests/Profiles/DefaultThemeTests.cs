using ReelNest.Api.Profiles;

namespace ReelNest.Api.Tests.Profiles;

/// <summary>R78: the theme setting picks the default until an admin stores one.</summary>
public sealed class DefaultThemeTests
{
    [Theory]
    [InlineData("green", "green", false)]
    [InlineData("GREEN ", "green", false)]
    [InlineData("nope", "azure", true)]
    [InlineData("", "azure", false)]
    [InlineData(null, "azure", false)]
    public void TheSetting_PicksTheDefault(string? setting, string expected, bool unmatched)
    {
        var catalogue = new ThemeCatalogue(BuiltInThemes.Create(), setting);

        Assert.Equal(expected, catalogue.Default.Id);
        Assert.Equal(unmatched, catalogue.SettingUnmatched);
    }

    [Fact]
    public void ASettingNamingADisabledTheme_FallsBackToAzure()
    {
        var themes = BuiltInThemes.Create();
        themes.Single(theme => theme.Id == "green").SetEnabled(false);

        var catalogue = new ThemeCatalogue(themes, "green");

        Assert.Equal("azure", catalogue.Default.Id);
        Assert.True(catalogue.SettingUnmatched);
    }

    [Fact]
    public void AStoredDefault_SilencesTheUnmatchedSetting()
    {
        var themes = BuiltInThemes.Create();
        var catalogue = new ThemeCatalogue(themes, "nope");
        catalogue.MakeDefault("rose");

        Assert.Equal("rose", catalogue.Default.Id);
        Assert.False(catalogue.SettingUnmatched);
    }

    [Fact]
    public void WithAzureDisabledAndNoOtherChoice_TheFirstEnabledThemeIsTheDefault()
    {
        var themes = BuiltInThemes.Create();
        themes.Single(theme => theme.Id == "azure").SetEnabled(false);

        Assert.Equal("green", new ThemeCatalogue(themes, null).Default.Id);
    }
}
