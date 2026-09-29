namespace Ballast.Adapters.PostgresSQL.App.Storage;

/// <summary>
/// Persisted file blob backing <see cref="Ballast.Application.Interfaces.Storage.IStorageService"/>.
/// The pipeline entities reference files by <c>StorageObjectPath</c>; the bytes live here.
/// </summary>
public sealed class StoredFile
{
    /// <summary>Full object path (primary key), e.g. <c>ballast/{ownerId}/{product}/{assetType}/{fileName}</c>.</summary>
    public string ObjectPath { get; set; } = string.Empty;

    public byte[] Content { get; set; } = [];

    public string ContentType { get; set; } = "application/octet-stream";

    public DateTime CreatedAtUtc { get; set; }
}
