using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;

namespace ReelNest.Api.Tests.Accounts;

/// <summary>R40: <c>local</c> starts only with the owner's e-mail and a long enough password; otherwise the API stops.</summary>
public sealed class AuthModeStartupTests
{
    [Theory]
    [InlineData(null, "a-long-password", "ADMIN_EMAIL is required in local mode")]
    [InlineData(" ", "a-long-password", "ADMIN_EMAIL is required in local mode")]
    [InlineData("owner@example.com", null, "ADMIN_PASSWORD is required in local mode")]
    [InlineData("owner@example.com", "1234567", "ADMIN_PASSWORD needs at least 8 characters")]
    public void Local_WithoutTheOwnersSettings_StopsTheApi(string? email, string? password, string message)
    {
        using var factory = new TestApp(builder =>
        {
            builder.UseSetting("Auth:Mode", "local");
            builder.UseSetting("Auth:AdminEmail", email);
            builder.UseSetting("Auth:AdminPassword", password);
        });

        var error = Assert.Throws<InvalidOperationException>(() => factory.CreateClient());

        Assert.Equal(message, error.Message);
    }

    [Fact]
    public void Oidc_StopsTheApi()
    {
        using var factory = new TestApp(builder => builder.UseSetting("Auth:Mode", "oidc"));

        var error = Assert.Throws<InvalidOperationException>(() => factory.CreateClient());

        Assert.Equal("Auth mode 'oidc' is not available yet (AUTH-3); use none or local", error.Message);
    }
}
