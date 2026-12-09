using System.Net.Http.Json;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;

namespace UtubeRest.Tests;

public class LibraryListingTests
{
    private sealed record Item(string Path);

    private sealed record KindItem(string Path, string? FolderKind);

    [Fact]
    public async Task Items_CarryTheirFolderKind()
    {
        var root = Directory.CreateTempSubdirectory("udownload-list-");
        try
        {
            foreach (var file in new[] { "dQw4w9WgXcQ/audio/q/Song.[dQw4w9WgXcQ].m4a", "Song [dQw4w9WgXcQ].webm" })
            {
                var full = Path.Combine(root.FullName, file);
                Directory.CreateDirectory(Path.GetDirectoryName(full)!);
                File.WriteAllText(full, "x");
            }

            using var factory = new WebApplicationFactory<Program>()
                .WithWebHostBuilder(builder => builder.UseSetting("Storage:DownloadsPath", root.FullName));
            using var client = factory.CreateClient();

            var items = await client.GetFromJsonAsync<List<KindItem>>("/api/StreamStorage/files");

            Assert.Equal(
                [new KindItem("Song [dQw4w9WgXcQ].webm", ""), new KindItem("dQw4w9WgXcQ/audio/q/Song.[dQw4w9WgXcQ].m4a", "audio")],
                items!.OrderBy(item => item.Path, StringComparer.Ordinal));
        }
        finally
        {
            root.Delete(recursive: true);
        }
    }

    [Fact]
    public async Task InfoFiles_AreHidden()
    {
        var root = Directory.CreateTempSubdirectory("udownload-list-");
        try
        {
            foreach (var file in new[]
            {
                "dQw4w9WgXcQ/audio/q/Song.[dQw4w9WgXcQ].m4a",
                "dQw4w9WgXcQ/description.md",
                "dQw4w9WgXcQ/manifest.json",
                // Only the info files of a video folder are hidden, not the user's own files.
                "manifest.json",
                "own/notes/description.md",
            })
            {
                var full = Path.Combine(root.FullName, file);
                Directory.CreateDirectory(Path.GetDirectoryName(full)!);
                File.WriteAllText(full, "x");
            }

            using var factory = new WebApplicationFactory<Program>()
                .WithWebHostBuilder(builder => builder.UseSetting("Storage:DownloadsPath", root.FullName));
            using var client = factory.CreateClient();

            var items = await client.GetFromJsonAsync<List<Item>>("/api/StreamStorage/files");

            Assert.Equal(
                ["dQw4w9WgXcQ/audio/q/Song.[dQw4w9WgXcQ].m4a", "manifest.json", "own/notes/description.md"],
                items!.Select(item => item.Path).Order(StringComparer.Ordinal));
        }
        finally
        {
            root.Delete(recursive: true);
        }
    }
}
