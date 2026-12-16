using System.Globalization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Options;
using Microsoft.Net.Http.Headers;
using ReelNest.Api.Accounts.Contracts;
using ReelNest.Api.Acquisition.Contracts;
using ReelNest.Api.Host;

namespace ReelNest.Api.Storage;

/// <summary>
/// The stored files: list, play, delete, empty folders, disk space. Keeps the <c>api/StreamStorage</c> routes it shared with Import.
/// Every signed-in user lists and plays; only an admin deletes files and removes empty folders, in every mode (R91).
/// </summary>
[Route("api/StreamStorage")]
[ApiController]
public class StorageController : ControllerBase
{
    private readonly string _mediaRoot;
    private readonly ICurrentUser _currentUser;

    public StorageController(IOptions<StorageOptions> storageOptions, ICurrentUser currentUser)
    {
        _mediaRoot = storageOptions.Value.DownloadsRoot;
        _currentUser = currentUser;
    }

    [HttpGet("files")]
    public ActionResult<IEnumerable<DownloadedFileItem>> GetFiles()
    {
        var baseDir = Path.GetFullPath(_mediaRoot);
        if (!Directory.Exists(baseDir))
        {
            return Ok(Array.Empty<DownloadedFileItem>());
        }

        var files = Directory
            .EnumerateFiles(baseDir, "*", SearchOption.AllDirectories)
            .Select(path => new FileInfo(path))
            .Where(file => file.Exists && !file.Name.StartsWith('.'))
            .OrderByDescending(file => file.LastWriteTimeUtc)
            .Select(file =>
            {
                var path = Path.GetRelativePath(baseDir, file.FullName).Replace('\\', '/');
                return new DownloadedFileItem
                {
                    Name = file.Name,
                    Path = path,
                    SizeBytes = file.Length,
                    ModifiedAtUtc = file.LastWriteTimeUtc,
                    ContentType = GetContentType(file.Extension),
                    IsPlayable = IsPlayableExtension(file.Extension),
                    FolderKind = FolderKind.FromPath(path),
                };
            })
            .Where(item => !InfoFiles.IsInfoFile(item.Path))
            .ToList();

        return Ok(files);
    }

    /// <summary>Each top-level folder of the downloads folder with the size of every file below it, by name (R93); none when the folder is missing.</summary>
    [HttpGet("folders")]
    public ActionResult<IEnumerable<FolderSize>> GetFolders()
    {
        var baseDir = Path.GetFullPath(_mediaRoot);
        return Ok(Directory.Exists(baseDir) ? FolderSizes.Read(baseDir) : []);
    }

    [HttpGet("space")]
    public ActionResult<DiskSpace> GetSpace()
    {
        var baseDir = Path.GetFullPath(_mediaRoot);
        if (!Directory.Exists(baseDir))
        {
            return NotFound();
        }

        var drive = new DriveInfo(baseDir);
        return Ok(new DiskSpace(drive.TotalSize, drive.AvailableFreeSpace));
    }

    [HttpDelete("files")]
    public IActionResult DeleteFile([FromQuery] string path)
    {
        if (!_currentUser.IsAdmin)
            return AdminsOnly("Only admins can delete files.");

        var fullPath = LibraryPath.Resolve(_mediaRoot, path ?? string.Empty);
        if (fullPath is null)
            return BadRequest("Invalid path");

        return LibraryDelete.Delete(fullPath) ? NoContent() : NotFound();
    }

    [HttpDelete("empty-folders")]
    public ActionResult<EmptyFoldersRemoved> DeleteEmptyFolders()
    {
        if (!_currentUser.IsAdmin)
            return AdminsOnly("Only admins can remove empty folders.");

        var baseDir = Path.GetFullPath(_mediaRoot);
        var removed = Directory.Exists(baseDir) ? EmptyFolders.Remove(baseDir) : 0;

        return Ok(new EmptyFoldersRemoved(removed));
    }

    private ObjectResult AdminsOnly(string detail) =>
        Problem(detail: detail, statusCode: StatusCodes.Status403Forbidden);

    [HttpGet("stream")]
    public async Task<IActionResult> Stream([FromQuery] string path)
    {
        if (string.IsNullOrWhiteSpace(path))
            return BadRequest("Missing path");

        var fullPath = LibraryPath.Resolve(_mediaRoot, path);
        if (fullPath is null)
            return BadRequest("Invalid path");

        if (!System.IO.File.Exists(fullPath))
            return NotFound();

        var fileInfo = new FileInfo(fullPath);
        var contentType = GetContentType(fileInfo.Extension);

        var rangeHeader = Request.Headers[HeaderNames.Range].ToString();
        long start = 0;
        long end = fileInfo.Length - 1;
        var isRangeRequest = false;

        if (!string.IsNullOrEmpty(rangeHeader) && rangeHeader.StartsWith("bytes=", StringComparison.OrdinalIgnoreCase))
        {
            isRangeRequest = TryParseRange(rangeHeader, fileInfo.Length, out start, out end);
        }

        Response.Headers[HeaderNames.AcceptRanges] = "bytes";
        Response.Headers[HeaderNames.CacheControl] = "no-cache";

        var length = end - start + 1;
        await using var stream = new FileStream(fullPath, FileMode.Open, FileAccess.Read, FileShare.Read);
        stream.Seek(start, SeekOrigin.Begin);

        if (isRangeRequest)
        {
            Response.StatusCode = StatusCodes.Status206PartialContent;
            Response.Headers[HeaderNames.ContentRange] = $"bytes {start}-{end}/{fileInfo.Length}";
        }

        Response.ContentType = contentType;
        Response.ContentLength = length;

        const int bufferSize = 64 * 1024;
        var buffer = new byte[bufferSize];
        long remaining = length;
        while (remaining > 0)
        {
            var toRead = (int)Math.Min(bufferSize, remaining);
            var read = await stream.ReadAsync(buffer.AsMemory(0, toRead));
            if (read <= 0)
            {
                break;
            }

            await Response.Body.WriteAsync(buffer.AsMemory(0, read));
            remaining -= read;
        }

        return new EmptyResult();
    }


    private static bool TryParseRange(string rangeHeader, long fileLength, out long start, out long end)
    {
        start = 0;
        end = fileLength - 1;

        var parts = rangeHeader.Substring("bytes=".Length).Split(',', StringSplitOptions.RemoveEmptyEntries);
        if (parts.Length == 0)
        {
            return false;
        }

        var range = parts[0].Trim();
        var dashIndex = range.IndexOf('-');
        if (dashIndex < 0)
        {
            return false;
        }

        var startStr = range[..dashIndex].Trim();
        var endStr = range[(dashIndex + 1)..].Trim();

        if (startStr.Length == 0 && endStr.Length > 0)
        {
            if (!long.TryParse(endStr, NumberStyles.Integer, CultureInfo.InvariantCulture, out var suffix))
            {
                return false;
            }

            if (suffix <= 0)
            {
                return false;
            }

            start = Math.Max(fileLength - suffix, 0);
            end = fileLength - 1;
            return true;
        }

        if (!long.TryParse(startStr, NumberStyles.Integer, CultureInfo.InvariantCulture, out start))
        {
            return false;
        }

        if (endStr.Length == 0)
        {
            end = fileLength - 1;
            return true;
        }

        if (!long.TryParse(endStr, NumberStyles.Integer, CultureInfo.InvariantCulture, out end))
        {
            return false;
        }

        return start >= 0 && end < fileLength && start <= end;
    }

    private static string GetContentType(string ext)
    {
        switch (ext.ToLowerInvariant())
        {
            case ".mkv": return "video/x-matroska";
            case ".mp4": return "video/mp4";
            case ".webm": return "video/webm";
            case ".ogg": return "video/ogg";
            case ".mp3": return "audio/mpeg";
            case ".wav": return "audio/wav";
            case ".m4a": return "audio/mp4";
            default: return "application/octet-stream";
        }
    }

    private static bool IsPlayableExtension(string ext)
    {
        switch (ext.ToLowerInvariant())
        {
            case ".mkv":
            case ".mp4":
            case ".webm":
            case ".ogg":
            case ".mp3":
            case ".wav":
            case ".m4a":
                return true;
            default:
                return false;
        }
    }
}

/// <summary>The filesystem holding the downloads folder (R31).</summary>
public sealed record DiskSpace(long TotalBytes, long FreeBytes);

/// <summary>How many empty folders a clean removed (R39).</summary>
public sealed record EmptyFoldersRemoved(int Removed);

public sealed class DownloadedFileItem
{
    public string Name { get; set; } = string.Empty;
    public string Path { get; set; } = string.Empty;
    public long SizeBytes { get; set; }
    public DateTime ModifiedAtUtc { get; set; }
    public string ContentType { get; set; } = "application/octet-stream";
    public bool IsPlayable { get; set; }
    /// <summary><c>audio</c>, <c>video</c> or <c>merge</c>; empty outside a kind folder (R37).</summary>
    public string FolderKind { get; set; } = string.Empty;
}
