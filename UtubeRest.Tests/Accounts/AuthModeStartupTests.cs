using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;

namespace UtubeRest.Tests.Accounts;

/// <summary>R40: a mode not available yet stops the API instead of running it open.</summary>
public sealed class AuthModeStartupTests
{
    [Fact]
    public void Local_StopsTheApi()
    {
        using var factory = new WebApplicationFactory<Program>()
            .WithWebHostBuilder(builder => builder.UseSetting("Auth:Mode", "local"));

        var error = Assert.Throws<InvalidOperationException>(() => factory.CreateClient());

        Assert.Equal("Auth mode 'local' is not available yet (AUTH-2); use none", error.Message);
    }
}
