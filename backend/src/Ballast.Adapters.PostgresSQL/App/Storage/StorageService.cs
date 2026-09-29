using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using Ballast.Application.Interfaces.Storage;
using Ballast.Application.Options;
using Ballast.Adapters.PostgresSQL.App;

namespace Ballast.Adapters.PostgresSQL.App.Storage;

/// <summary>
/// EF Core implementation of <see cref="IStorageService"/>. File bytes are persisted to the
/// <c>StoredFiles</c> table (bytea); pipeline entities reference them by object path. Signed
/// URLs point at the app's own file-serving endpoint (<c>/v1/ballast/files/{path}</c>).
/// </summary>
public sealed class StorageService(BallastAppDbContext db, IOptions<StorageOptions> options) : IStorageService
{
    private readonly StorageOptions _options = options.Value;

    public async Task<string> UploadAsync(
        string root, string ownerId, string product, string assetType, string fileName,
        Stream content, string contentType, CancellationToken cancellationToken = default)
    {
        var path = $"{root}/{ownerId}/{product}/{assetType}/{fileName}";

        using var ms = new MemoryStream();
        await content.CopyToAsync(ms, cancellationToken).ConfigureAwait(false);
        var bytes = ms.ToArray();

        var existing = await db.StoredFiles
            .FirstOrDefaultAsync(f => f.ObjectPath == path, cancellationToken)
            .ConfigureAwait(false);
        if (existing == null)
        {
            db.StoredFiles.Add(new StoredFile
            {
                ObjectPath = path,
                Content = bytes,
                ContentType = contentType,
                CreatedAtUtc = DateTime.UtcNow,
            });
        }
        else
        {
            existing.Content = bytes;
            existing.ContentType = contentType;
        }

        await db.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
        return path;
    }

    public Task<string?> GetSignedUrlAsync(
        string? objectPath, TimeSpan expiration, string? downloadAsFileName = null,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(objectPath))
            return Task.FromResult<string?>(null);
        var baseUrl = _options.ApiBaseUrl?.TrimEnd('/') ?? "https://localhost:7017";
        return Task.FromResult<string?>($"{baseUrl}/v1/ballast/files/{objectPath}");
    }

    public async Task<byte[]?> ReadObjectAsync(string objectPath, CancellationToken cancellationToken = default)
    {
        var file = await db.StoredFiles.AsNoTracking()
            .FirstOrDefaultAsync(f => f.ObjectPath == objectPath, cancellationToken)
            .ConfigureAwait(false);
        return file?.Content;
    }

    public async Task DeleteAsync(
        string root, string ownerId, string? product = null, string? assetType = null,
        string? fileName = null, CancellationToken cancellationToken = default)
    {
        string prefix;
        if (fileName != null)
            prefix = $"{root}/{ownerId}/{product}/{assetType}/{fileName}";
        else if (assetType != null)
            prefix = $"{root}/{ownerId}/{product}/{assetType}/";
        else if (product != null)
            prefix = $"{root}/{ownerId}/{product}/";
        else
            prefix = $"{root}/{ownerId}/";

        var toRemove = await db.StoredFiles
            .Where(f => f.ObjectPath.StartsWith(prefix))
            .ToListAsync(cancellationToken)
            .ConfigureAwait(false);
        if (toRemove.Count == 0)
            return;

        db.StoredFiles.RemoveRange(toRemove);
        await db.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
    }

    public async Task DeleteObjectAsync(string objectPath, CancellationToken cancellationToken = default)
    {
        var file = await db.StoredFiles
            .FirstOrDefaultAsync(f => f.ObjectPath == objectPath, cancellationToken)
            .ConfigureAwait(false);
        if (file == null)
            return;

        db.StoredFiles.Remove(file);
        await db.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
    }
}
