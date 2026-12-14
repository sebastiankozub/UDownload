using System.Net.Http.Json;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using ReelNest.Api.Accounts;

namespace ReelNest.Api.Tests.Accounts;

/// <summary>R52: in <c>local</c> mode every start makes sure the owner from <c>.env</c> exists, and <c>.env</c> wins.</summary>
public sealed class OwnerSeedTests
{
    private sealed record Owner(List<AppUser> Users, List<IdentityUser<Guid>> Accounts, List<Login> Logins);

    [Fact]
    public async Task FirstStart_CreatesTheOwner_AndTheNextStartAddsNothing()
    {
        using var data = new TestDataFolder();

        await Start(data);
        var owner = await Start(data);

        var user = Assert.Single(owner.Users);
        Assert.Equal((OwnerUser.Id, "Owner", "admin"), (user.Id, user.Name, user.Role));
        var account = Assert.Single(owner.Accounts);
        Assert.Equal(TestApp.OwnerEmail, account.Email);
        var login = Assert.Single(owner.Logins);
        Assert.Equal(("local", account.Id.ToString(), OwnerUser.Id), (login.Provider, login.Key, login.UserId));
    }

    [Fact]
    public async Task ChangedPassword_ReplacesTheStoredOne()
    {
        using var data = new TestDataFolder();
        await Start(data);

        var owner = await Start(data, password: "another-password");

        Assert.Single(owner.Users);
        Assert.Single(owner.Logins);
        var account = Assert.Single(owner.Accounts);
        Assert.False(await PasswordWorks(data, account, TestApp.OwnerPassword, "another-password"));
        Assert.True(await PasswordWorks(data, account, "another-password", "another-password"));
    }

    [Fact]
    public async Task ChangedEmail_ReplacesTheStoredOne()
    {
        using var data = new TestDataFolder();
        await Start(data);

        var owner = await Start(data, email: "new-owner@example.com");

        Assert.Single(owner.Users);
        Assert.Single(owner.Logins);
        var account = Assert.Single(owner.Accounts);
        Assert.Equal("new-owner@example.com", account.Email);
        Assert.Equal("new-owner@example.com", account.UserName);
    }

    // An e-mail an admin gave to a member cannot become the owner's: the start stops with a message, the member keeps it.
    [Fact]
    public async Task AnEmailAMemberHas_StopsTheStart_NamingAdminEmail()
    {
        using var data = new TestDataFolder();
        await using (var first = TestApp.Local(data))
        {
            using var owner = await Family.Owner(first);
            await Family.Create(owner, "Ann", "ann@example.com");
        }

        await using var second = TestApp.Local(data, email: "ANN@example.com");
        var error = Assert.Throws<InvalidOperationException>(() => second.CreateClient());

        Assert.Contains("ADMIN_EMAIL", error.Message);
        Assert.Contains("another user", error.Message);
        await using var again = TestApp.Local(data);
        using var ann = await Family.SignedIn(again, "ann@example.com");
    }

    // R69: a sign-up still waiting never signed in, so the owner's start takes its e-mail and removes it.
    [Fact]
    public async Task AnEmailAWaitingSignUpHas_IsTakenByTheOwner_AndTheSignUpIsRemoved()
    {
        using var data = new TestDataFolder();
        await using (var first = TestApp.Local(data, configure: SignUpApproval))
        {
            using var client = first.CreateClient();
            await SignUpEndpointTests.SignUp(client, "Eve", "boss@example.com", Family.MemberPassword);
        }

        await using var second = TestApp.Local(data, email: "BOSS@example.com", configure: SignUpApproval);
        using var owner = await Family.SignedIn(second, "BOSS@example.com", TestApp.OwnerPassword);

        var users = await Family.List(owner);
        Assert.Equal([(OwnerUser.Id, "BOSS@example.com")], users.Select(u => (u.Id, u.Email)));
        using var scope = second.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AccountsDbContext>();
        Assert.Equal(1, await db.Users.CountAsync());
        Assert.Equal(1, await db.Logins.CountAsync());
    }

    // R61 still holds for every holder that is not waiting: enabled, approved and then disabled, or made by an admin.
    [Theory]
    [InlineData("open", false, false)]
    [InlineData("approval", true, true)]
    public async Task AnEmailASignUpNotWaitingHas_StopsTheStart(string setting, bool approve, bool disableAfter)
    {
        using var data = new TestDataFolder();
        await using (var first = TestApp.Local(data, configure: b => b.UseSetting("Auth:SignUp", setting)))
        {
            using var client = first.CreateClient();
            await SignUpEndpointTests.SignUp(client, "Eve", "boss@example.com", Family.MemberPassword);
            using var owner = await Family.Owner(first);
            var eve = (await Family.List(owner)).Single(u => u.Name == "Eve");
            if (approve)
                await owner.PutAsJsonAsync($"/api/Users/{eve.Id}/enabled", new { enabled = true });
            if (disableAfter)
                await owner.PutAsJsonAsync($"/api/Users/{eve.Id}/enabled", new { enabled = false });
        }

        await using var second = TestApp.Local(data, email: "boss@example.com");
        var error = Assert.Throws<InvalidOperationException>(() => second.CreateClient());

        Assert.Contains("ADMIN_EMAIL", error.Message);
        await using var again = TestApp.Local(data);
        using var owner2 = await Family.Owner(again);
        Assert.Contains(await Family.List(owner2), u => u.Email == "boss@example.com" && !u.Owner);
    }

    private static void SignUpApproval(IWebHostBuilder builder) => builder.UseSetting("Auth:SignUp", "approval");

    private static async Task<Owner> Start(TestDataFolder data, string email = TestApp.OwnerEmail, string password = TestApp.OwnerPassword)
    {
        await using var app = TestApp.Local(data, email, password);
        using var client = app.CreateClient();
        using var scope = app.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AccountsDbContext>();
        return new Owner(await db.AppUsers.ToListAsync(), await db.Users.ToListAsync(), await db.Logins.ToListAsync());
    }

    private static async Task<bool> PasswordWorks(TestDataFolder data, IdentityUser<Guid> account, string tried, string settingsPassword)
    {
        await using var app = TestApp.Local(data, password: settingsPassword);
        using var client = app.CreateClient();
        using var scope = app.Services.CreateScope();
        var accounts = scope.ServiceProvider.GetRequiredService<UserManager<IdentityUser<Guid>>>();
        return await accounts.CheckPasswordAsync((await accounts.FindByIdAsync(account.Id.ToString()))!, tried);
    }
}
