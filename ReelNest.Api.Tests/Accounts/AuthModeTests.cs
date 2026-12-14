using Microsoft.Extensions.Configuration;
using ReelNest.Api.Accounts;

namespace ReelNest.Api.Tests.Accounts;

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
    [InlineData("local")]
    [InlineData(" Local ")]
    public void Local_IsKnown(string value)
    {
        Assert.Equal(AuthMode.Local, AuthModeSetting.Read(value));
    }

    [Fact]
    public void Oidc_IsNotAvailableYet()
    {
        var error = Assert.Throws<InvalidOperationException>(() => AuthModeSetting.Read(" OIDC"));

        Assert.Equal("Auth mode 'oidc' is not available yet (AUTH-3); use none or local", error.Message);
    }

    // R51: plain docker run passes AUTH_MODE as it is; compose and appsettings use Auth:Mode.
    [Theory]
    [InlineData(null, "local", AuthMode.Local)]
    [InlineData("", "local", AuthMode.Local)]
    [InlineData("none", "local", AuthMode.None)]
    [InlineData("local", null, AuthMode.Local)]
    [InlineData(null, null, AuthMode.None)]
    public void AuthModeVariable_IsReadWhenAuthModeSettingIsUnset(string? setting, string? variable, AuthMode mode)
    {
        Assert.Equal(mode, AuthModeSetting.Read(Configuration(("Auth:Mode", setting), ("AUTH_MODE", variable))));
    }

    internal static IConfiguration Configuration(params (string Key, string? Value)[] values) =>
        new ConfigurationBuilder()
            .AddInMemoryCollection(values.Select(v => new KeyValuePair<string, string?>(v.Key, v.Value)))
            .Build();

    [Theory]
    [InlineData("nonee")]
    [InlineData("off")]
    public void UnknownMode_IsRefused(string value)
    {
        var error = Assert.Throws<InvalidOperationException>(() => AuthModeSetting.Read(value));

        Assert.Equal($"Unknown auth mode '{value}'; use none, local or oidc", error.Message);
    }
}
