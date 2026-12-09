using UtubeRest.Accounts;

namespace UtubeRest.Tests.Accounts;

/// <summary>R40: the API starts only with a known auth mode it supports.</summary>
public sealed class AuthModeTests
{
    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("none")]
    [InlineData(" None ")]
    [InlineData("NONE")]
    public void None_IsTheDefault(string? value)
    {
        Assert.Equal(AuthMode.None, AuthModeSetting.Read(value));
    }

    [Theory]
    [InlineData("local", "Auth mode 'local' is not available yet (AUTH-2); use none")]
    [InlineData(" OIDC", "Auth mode 'oidc' is not available yet (AUTH-3); use none")]
    public void LocalAndOidc_AreNotAvailableYet(string value, string message)
    {
        var error = Assert.Throws<InvalidOperationException>(() => AuthModeSetting.Read(value));

        Assert.Equal(message, error.Message);
    }

    [Theory]
    [InlineData("nonee")]
    [InlineData("off")]
    public void UnknownMode_IsRefused(string value)
    {
        var error = Assert.Throws<InvalidOperationException>(() => AuthModeSetting.Read(value));

        Assert.Equal($"Unknown auth mode '{value}'; use none, local or oidc", error.Message);
    }
}
