using System.Net;
using System.Net.Http.Json;
using Microsoft.Extensions.DependencyInjection;
using ReelNest.Api.Accounts;

namespace ReelNest.Api.Tests.Accounts;

/// <summary>R57: what creating a user refuses, and two creates of one e-mail at once.</summary>
public sealed class CreateUserTests
{
    private sealed record Problem(string? Detail);

    [Fact]
    public async Task ATakenEmail_InAnyCase_Gets409()
    {
        await using var app = TestApp.Local();
        using var owner = await Family.Owner(app);
        await Family.Create(owner, "Ann", "ann@example.com");

        var again = await Family.Post(owner, "Ann two", "ANN@example.com");
        var theOwners = await Family.Post(owner, "Owner two", TestApp.OwnerEmail.ToUpperInvariant());

        Assert.Equal(HttpStatusCode.Conflict, again.StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, theOwners.StatusCode);
        Assert.Equal(2, await CountAccounts(app));
    }

    [Theory]
    [InlineData("   ", "ann@example.com", Family.MemberPassword, "user", "name")]
    [InlineData(null, "ann@example.com", Family.MemberPassword, "user", "name")]
    [InlineData("101", "ann@example.com", Family.MemberPassword, "user", "name")]
    [InlineData("Ann", "ann", Family.MemberPassword, "user", "email")]
    [InlineData("Ann", null, Family.MemberPassword, "user", "email")]
    [InlineData("Ann", "ann@example.com", "1234567", "user", "password")]
    [InlineData("Ann", "ann@example.com", null, "user", "password")]
    [InlineData("Ann", "ann@example.com", Family.MemberPassword, "owner", "role")]
    [InlineData("Ann", "ann@example.com", Family.MemberPassword, "Admin", "role")]
    public async Task AnInvalidField_Gets400NamingIt_AndNothingIsCreated(string? name, string? email, string? password, string? role, string field)
    {
        await using var app = TestApp.Local();
        using var owner = await Family.Owner(app);
        if (name == "101")
            name = new string('a', 101);

        var response = await Family.Post(owner, name, email, password, role);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.StartsWith(field + ":", (await response.Content.ReadFromJsonAsync<Problem>())!.Detail);
        Assert.Single(await Family.List(owner));
        Assert.Equal(1, await CountAccounts(app));
    }

    [Fact]
    public async Task AHundredCharacterName_IsFine()
    {
        await using var app = TestApp.Local();
        using var owner = await Family.Owner(app);

        var response = await Family.Post(owner, new string('a', 100), "ann@example.com");

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
    }

    // The column holds 100 characters (UTF-16): a name of 60 family emoji (8 each) is over it, though only 60 "letters".
    [Fact]
    public async Task ANameOverTheColumnLength_Gets400()
    {
        await using var app = TestApp.Local();
        using var owner = await Family.Owner(app);
        var name = string.Concat(Enumerable.Repeat("👨‍👩‍👧", 60));

        var response = await Family.Post(owner, name, "ann@example.com");

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.StartsWith("name:", (await response.Content.ReadFromJsonAsync<Problem>())!.Detail);
    }

    // The e-mail is also Identity's user name, which by default allows only a few characters.
    [Theory]
    [InlineData("o'brien@example.com")]
    [InlineData("zoë@example.com")]
    [InlineData("first last@example.com")]
    public async Task AnyValidEmail_CanSignIn(string email)
    {
        await using var app = TestApp.Local();
        using var owner = await Family.Owner(app);

        var response = await Family.Post(owner, "Ann", email);

        if (email.Contains(' '))
        {
            Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
            Assert.StartsWith("email:", (await response.Content.ReadFromJsonAsync<Problem>())!.Detail);
            return;
        }
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        using var ann = await Family.SignedIn(app, email);
    }

    // Lessons: a rule checked on what was just read races; both creates run at once.
    [Fact]
    public async Task TwoCreatesOfOneEmailAtOnce_OneWins()
    {
        await using var app = TestApp.Local();
        using var owner = await Family.Owner(app);
        using var owner2 = await Family.Owner(app);

        var responses = await Task.WhenAll(
            Family.Post(owner, "Ann", "ann@example.com"),
            Family.Post(owner2, "Ann", "ann@example.com"));

        Assert.Equal([HttpStatusCode.Created, HttpStatusCode.Conflict], responses.Select(r => r.StatusCode).Order());
        Assert.Equal(2, (await Family.List(owner)).Count);
        Assert.Equal(2, await CountAccounts(app));
        using var scope = app.Services.CreateScope();
        Assert.Equal(2, scope.ServiceProvider.GetRequiredService<AccountsDbContext>().Logins.Count());
    }

    private static async Task<int> CountAccounts(TestApp app)
    {
        using var scope = app.Services.CreateScope();
        return await Task.FromResult(scope.ServiceProvider.GetRequiredService<AccountsDbContext>().Users.Count());
    }
}
