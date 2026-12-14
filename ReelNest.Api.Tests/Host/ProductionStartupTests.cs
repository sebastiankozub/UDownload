using System.Net;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.Hosting;

namespace ReelNest.Api.Tests.Host;

public class ProductionStartupTests
{
    [Fact]
    public async Task StartsWithoutDevelopmentSettings()
    {
        using var factory = new TestApp(builder => builder.UseEnvironment(Environments.Production));
        using var client = factory.CreateClient();

        var response = await client.GetAsync("/api/StreamStorage/files");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    // The proxy talks plain HTTP to the API, also in development, where an HTTPS port is configured (R26).
    [Fact]
    public async Task PlainHttpRequestIsNotRedirected()
    {
        using var factory = new TestApp(builder => builder.UseSetting("https_port", "8081"));
        using var client = factory.CreateClient(new WebApplicationFactoryClientOptions { AllowAutoRedirect = false });

        var response = await client.GetAsync("/api/StreamStorage/files");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }
}
