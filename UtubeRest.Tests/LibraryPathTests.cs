using UtubeRest.Service;

namespace UtubeRest.Tests;

public sealed class LibraryPathTests
{
    private static readonly string Root = Path.Combine(Path.GetTempPath(), "downloads");

    [Fact]
    public void ResolvesARelativePathInsideTheRoot()
    {
        Assert.Equal(Path.Combine(Root, "a", "b.mp4"), LibraryPath.Resolve(Root, "a/b.mp4"));
    }

    [Theory]
    [InlineData("")]
    [InlineData(".")]
    [InlineData("../x")]
    [InlineData("../downloads-x/f")]
    [InlineData("/etc/passwd")]
    public void RejectsAPathThatIsNotInsideTheRoot(string path)
    {
        Assert.Null(LibraryPath.Resolve(Root, path));
    }
}
