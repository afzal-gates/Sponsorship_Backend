using System.Text.Json;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using SponsorshipApp.Application.Common.Interfaces;

namespace SponsorshipApp.Infrastructure.Files;

public class LocalFileStorageOptions
{
    public const string SectionName = "FileStorage";
    /// <summary>Root directory where files are persisted. Should be mounted as a volume in prod.</summary>
    public string RootPath { get; set; } = "uploads";
}

/// <summary>
/// Stores uploaded files on local disk. Each file gets a UUID storage key plus a sibling
/// .meta.json file recording the original filename and content type — so the download endpoint
/// can return the correct headers without keeping that info in the main DB.
/// </summary>
public class LocalFileStorage : IFileStorage
{
    private readonly string _root;
    private readonly ILogger<LocalFileStorage> _logger;

    public LocalFileStorage(IOptions<LocalFileStorageOptions> options, ILogger<LocalFileStorage> logger)
    {
        _logger = logger;
        _root = Path.IsPathRooted(options.Value.RootPath)
            ? options.Value.RootPath
            : Path.Combine(AppContext.BaseDirectory, options.Value.RootPath);

        Directory.CreateDirectory(_root);
        _logger.LogInformation("LocalFileStorage rooted at {Root}", _root);
    }

    public async Task<StoredFile> SaveAsync(Stream content, string originalFileName, string contentType, long sizeBytes, CancellationToken ct = default)
    {
        var ext = Path.GetExtension(originalFileName);
        var storageKey = $"{Guid.NewGuid():N}{ext}";
        var filePath = ResolvePath(storageKey);
        var metaPath = filePath + ".meta.json";

        await using (var fs = new FileStream(filePath, FileMode.CreateNew, FileAccess.Write, FileShare.None))
        {
            await content.CopyToAsync(fs, ct);
        }

        var meta = new FileMetadata(originalFileName, contentType, sizeBytes);
        await File.WriteAllTextAsync(metaPath, JsonSerializer.Serialize(meta), ct);

        return new StoredFile(storageKey, originalFileName, contentType, sizeBytes);
    }

    public async Task<FileReadResult?> OpenAsync(string storageKey, CancellationToken ct = default)
    {
        var filePath = ResolvePath(storageKey);
        if (!File.Exists(filePath)) return null;

        var metaPath = filePath + ".meta.json";
        FileMetadata meta;
        if (File.Exists(metaPath))
        {
            meta = JsonSerializer.Deserialize<FileMetadata>(await File.ReadAllTextAsync(metaPath, ct))
                   ?? new FileMetadata(storageKey, "application/octet-stream", new FileInfo(filePath).Length);
        }
        else
        {
            meta = new FileMetadata(storageKey, "application/octet-stream", new FileInfo(filePath).Length);
        }

        var stream = new FileStream(filePath, FileMode.Open, FileAccess.Read, FileShare.Read);
        return new FileReadResult(stream, meta.ContentType, meta.OriginalFileName, meta.SizeBytes);
    }

    public Task<bool> DeleteAsync(string storageKey, CancellationToken ct = default)
    {
        var filePath = ResolvePath(storageKey);
        if (!File.Exists(filePath)) return Task.FromResult(false);
        File.Delete(filePath);
        var meta = filePath + ".meta.json";
        if (File.Exists(meta)) File.Delete(meta);
        return Task.FromResult(true);
    }

    private string ResolvePath(string storageKey)
    {
        // Block any traversal — storage keys must be flat filenames.
        if (storageKey.Contains('/') || storageKey.Contains('\\') || storageKey.Contains(".."))
            throw new ArgumentException("Invalid storage key");
        return Path.Combine(_root, storageKey);
    }

    private record FileMetadata(string OriginalFileName, string ContentType, long SizeBytes);
}
