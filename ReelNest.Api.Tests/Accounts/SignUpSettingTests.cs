using ReelNest.Api.Accounts;

namespace ReelNest.Api.Tests.Accounts;

/// <summary>R67: LOCAL_SIGNUP picks who may sign up in local mode; approval when unset.</summary>
public sealed class SignUpSettingTests
{
    [Theory]
    [InlineData(null, null, SignUpMode.Approval)]
    [InlineData("", null, SignUpMode.Approval)]
    [InlineData("   ", null, SignUpMode.Approval)]
    [InlineData(" Open ", null, SignUpMode.Open)]
    [InlineData("off", null, SignUpMode.Off)]
    [InlineData("APPROVAL", null, SignUpMode.Approval)]
    // R51: plain docker run passes LOCAL_SIGNUP as it is.
    [InlineData(null, "open", SignUpMode.Open)]
    [InlineData("off", "open", SignUpMode.Off)]
    public void LocalSignUp_IsRead(string? setting, string? variable, SignUpMode expected)
    {
        Assert.Equal(expected, Read(setting, variable).SignUp);
    }

    [Fact]
    public void UnknownLocalSignUp_StopsTheStart()
    {
        var error = Assert.Throws<InvalidOperationException>(() => Read("maybe", null));

        Assert.Equal("Unknown LOCAL_SIGNUP 'maybe'; use off, approval or open", error.Message);
    }

    [Fact]
    public void LocalSignUp_IsReadOnlyInLocalMode()
    {
        var settings = AuthSettings.Read(AuthModeTests.Configuration(("Auth:Mode", "none"), ("Auth:SignUp", "maybe")));

        Assert.Equal(AuthMode.None, settings.Mode);
    }

    private static AuthSettings Read(string? setting, string? variable) =>
        AuthSettings.Read(AuthModeTests.Configuration(
            ("Auth:Mode", "local"),
            ("Auth:AdminEmail", "owner@x.org"),
            ("Auth:AdminPassword", "12345678"),
            ("Auth:SignUp", setting),
            ("LOCAL_SIGNUP", variable)));
}
