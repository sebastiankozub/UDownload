using System.Net;
using System.Net.Http.Json;

namespace ReelNest.Api.Tests.Accounts;

/// <summary>Signs people in to a <c>local</c>-mode <see cref="TestApp"/> and adds family members through <c>/api/Users</c>.</summary>
internal static class Family
{
    public const string MemberPassword = "member-password";

    public sealed record UserView(Guid Id, string Name, string Email, string Role, bool Enabled, bool Owner, bool Waiting = false);

    public sealed record Me(Guid Id, string Name, bool Admin, string Mode);

    public static Task<HttpResponseMessage> SignIn(HttpClient client, string email, string password) =>
        client.PostAsJsonAsync("/api/Account/signin", new { email, password });

    /// <summary>A client of its own (its own cookies), signed in.</summary>
    public static async Task<HttpClient> SignedIn(TestApp app, string email, string password = MemberPassword)
    {
        var client = app.CreateClient();
        var response = await SignIn(client, email, password);
        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        return client;
    }

    public static Task<HttpClient> Owner(TestApp app) => SignedIn(app, TestApp.OwnerEmail, TestApp.OwnerPassword);

    public static Task<HttpResponseMessage> Post(HttpClient admin, string? name, string? email, string? password = MemberPassword, string? role = "user") =>
        admin.PostAsJsonAsync("/api/Users", new { name, email, password, role });

    public static async Task<UserView> Create(HttpClient admin, string name, string email, string role = "user")
    {
        var response = await Post(admin, name, email, MemberPassword, role);
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        return (await response.Content.ReadFromJsonAsync<UserView>())!;
    }

    public static async Task<List<UserView>> List(HttpClient admin) =>
        (await admin.GetFromJsonAsync<List<UserView>>("/api/Users"))!;
}
