using ReelNest.Api.Profiles;

namespace ReelNest.Api.Tests.Profiles;

/// <summary>R88 as a plain rule: which profile id a browser's cookies name, and whether the old one's id moves.</summary>
public sealed class ProfileCookieTests
{
    private static readonly Guid A = Guid.NewGuid(), B = Guid.NewGuid();

    [Fact]
    public void OnlyTheNewCookie_IsRead_NothingMoves() =>
        Assert.Equal((A, false), ProfileCookie.Choose(A.ToString(), null));

    [Fact]
    public void OnlyTheOldCookie_IsRead_AndMoves() =>
        Assert.Equal((A, true), ProfileCookie.Choose(null, A.ToString()));

    [Fact]
    public void BothCookies_TheNewOneWins_EvenWhenItIsNoId()
    {
        Assert.Equal((B, false), ProfileCookie.Choose(B.ToString(), A.ToString()));
        Assert.Equal(((Guid?)null, false), ProfileCookie.Choose("abc", A.ToString()));
    }

    [Fact]
    public void AnOldCookieThatIsNoId_NamesNothing() =>
        Assert.Equal(((Guid?)null, false), ProfileCookie.Choose(null, "abc"));
}
