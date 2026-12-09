using System.Net;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.Hosting;
using UtubeRest.Accounts;

namespace UtubeRest.Tests.Accounts;

/// <summary>In <c>none</c> mode every request is the Owner, with no cookie or header (decision 003).</summary>
public sealed class AccountEndpointTests
{
    private sealed record Me(Guid Id, string Name, bool Admin, string Mode);

    [Fact]
    public async Task None_AnswersTheOwner()
    {
        using var factory = new WebApplicationFactory<Program>();
        using var client = factory.CreateClient();

        var response = await client.GetAsync("/api/Account/me");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal(new Me(OwnerUser.Id, "Owner", true, "none"), await response.Content.ReadFromJsonAsync<Me>());
    }

    // /api/Values is left out: it runs ffmpeg and yt-dlp, which exist only in the container.
    [Fact]
    public async Task None_KeepsEndpointsOpen()
    {
        using var factory = new WebApplicationFactory<Program>()
            .WithWebHostBuilder(builder => builder.UseEnvironment(Environments.Development));
        using var client = factory.CreateClient();

        Assert.Equal(HttpStatusCode.OK, (await client.GetAsync("/api/StreamStorage/files")).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await client.GetAsync("/swagger/v1/swagger.json")).StatusCode);
    }
}
