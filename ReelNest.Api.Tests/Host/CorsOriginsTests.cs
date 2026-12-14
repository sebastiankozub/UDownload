using Microsoft.Extensions.Configuration;
using ReelNest.Api.Host;

namespace ReelNest.Api.Tests.Host;

public class CorsOriginsTests
{
    [Fact]
    public void AddsTheFrontOriginFromSettings()
    {
        var settings = Settings(("Cors:FrontOrigin", "http://nas:64300/"));

        Assert.Equal(["http://localhost:64100", "http://localhost:64200", "http://nas:64300"], CorsOrigins.From(settings));
    }

    [Fact]
    public void ListsAnOriginOnce()
    {
        var settings = Settings(("Cors:FrontOrigin", "http://localhost:64200"));

        Assert.Equal(["http://localhost:64100", "http://localhost:64200"], CorsOrigins.From(settings));
    }

    [Fact]
    public void WithoutFrontOrigin_ListsTheConfiguredOnes()
    {
        Assert.Equal(["http://localhost:64100", "http://localhost:64200"], CorsOrigins.From(Settings()));
    }

    private static IConfiguration Settings(params (string Key, string Value)[] extra)
    {
        var values = new Dictionary<string, string?>
        {
            ["Cors:AllowedOrigins:0"] = "http://localhost:64100",
            ["Cors:AllowedOrigins:1"] = "http://localhost:64200",
        };
        foreach (var (key, value) in extra)
            values[key] = value;

        return new ConfigurationBuilder().AddInMemoryCollection(values).Build();
    }
}
