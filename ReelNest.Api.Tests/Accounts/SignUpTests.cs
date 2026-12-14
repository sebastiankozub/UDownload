using System.Net;
using System.Net.Http.Json;
using static ReelNest.Api.Tests.Accounts.SignUpEndpointTests;

namespace ReelNest.Api.Tests.Accounts;

/// <summary>R57, R68: what a sign-up refuses, and two sign-ups of one e-mail at once.</summary>
public sealed class SignUpTests
{
    private sealed record Problem(string? Detail);

    [Theory]
    [InlineData("approval", "  ", "eve@example.com", "12345678", "name")]
    [InlineData("open", "Eve", "eve @example.com", "12345678", "email")]
    [InlineData("approval", "Eve", "eve@example.com", "1234567", "password")]
    public async Task AnInvalidField_Gets400NamingIt_AndNothingIsCreated(string setting, string name, string email, string password, string field)
    {
        await using var app = SignUpApp(setting);
        using var client = app.CreateClient();

        var response = await SignUp(client, name, email, password);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.StartsWith(field + ":", (await response.Content.ReadFromJsonAsync<Problem>())!.Detail);
        Assert.False(response.Headers.Contains("Set-Cookie"));
        Assert.Equal(1, CountAccounts(app));
    }

    [Theory]
    [InlineData("approval")]
    [InlineData("open")]
    public async Task ATakenEmail_InAnyCase_Gets409(string setting)
    {
        await using var app = SignUpApp(setting);
        using (var owner = await Family.Owner(app))
            await Family.Create(owner, "Bob", "bob@example.com");
        using var client = app.CreateClient();

        var response = await SignUp(client, "Bob two", "BOB@example.com");

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
        Assert.Equal("email: Another user has this e-mail", (await response.Content.ReadFromJsonAsync<Problem>())!.Detail);
        Assert.False(response.Headers.Contains("Set-Cookie"));
        Assert.Equal(2, CountAccounts(app));
    }

    // Lessons: a rule checked on what was just read races; both sign-ups run at once.
    [Fact]
    public async Task TwoSignUpsOfOneEmailAtOnce_OneWins()
    {
        await using var app = SignUpApp("open");
        using var first = app.CreateClient();
        using var second = app.CreateClient();

        var responses = await Task.WhenAll(SignUp(first), SignUp(second));

        Assert.Equal([HttpStatusCode.Created, HttpStatusCode.Conflict], responses.Select(r => r.StatusCode).Order());
        Assert.Equal(2, CountAccounts(app));
    }
}
