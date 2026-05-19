namespace SponsorshipApp.Application.Common.Interfaces;

public interface IFileStorage
{
    /// <summary>
    /// Persists the stream and returns metadata. <paramref name="originalFileName"/> is kept
    /// only for display; the storage key is generated server-side.
    /// </summary>
    Task<StoredFile> SaveAsync(
        Stream content,
        string originalFileName,
        string contentType,
        long sizeBytes,
        CancellationToken ct = default);

    /// <summary>Returns null when the file doesn't exist.</summary>
    Task<FileReadResult?> OpenAsync(string storageKey, CancellationToken ct = default);

    Task<bool> DeleteAsync(string storageKey, CancellationToken ct = default);
}

public record StoredFile(string StorageKey, string OriginalFileName, string ContentType, long SizeBytes);

public record FileReadResult(Stream Content, string ContentType, string OriginalFileName, long SizeBytes);
