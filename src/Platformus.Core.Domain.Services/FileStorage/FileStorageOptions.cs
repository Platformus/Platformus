// SPDX-FileCopyrightText: Dmitry Sikorsky <dmitry@sikorsky.pro>
// SPDX-License-Identifier: Apache-2.0

namespace Platformus.Core.Domain.Services.FileStorage;

/// <summary>
/// File storage parameters, the "FileStorage" configuration section: where the files are stored and delivered, the
/// limits of the uploads, and how long the temporary files and the tokens of the private files live. Of the storage
/// parameters, the file system storage uses only <see cref="RootPath"/>, the remote storages (Amazon S3 and the
/// compatible ones, Azure Blob Storage) use the others too.
/// </summary>
public class FileStorageOptions
{
  /// <summary>
  /// Configuration section name.
  /// </summary>
  public const string SectionName = "FileStorage";

  /// <summary>
  /// Maximum <see cref="TokenLifetime"/>: a link to a private file isn't a permanent one.
  /// </summary>
  public static readonly TimeSpan MaximumTokenLifetime = TimeSpan.FromDays(365);

  /// <summary>
  /// Absolute URL the files are delivered at (e.g. "https://example.com/files", or "https://files.example.com" if they
  /// are delivered by a separate application). It's required, as the API returns the absolute URLs of the files (e.g.
  /// "https://example.com/files/k3f9x2qa/red-sneakers.jpg", the frontends can be on other domains), and the delivery
  /// is mapped at its path (e.g. "/files" or the root).
  /// </summary>
  public string BaseUrl { get; set; } = null!;

  /// <summary>
  /// Path the files are stored in. For the file system storage it's a directory, can be relative to the current
  /// directory ("files" by default). For the remote storages it's required and starts with the name of the bucket (S3)
  /// or the container (Azure Blob Storage), and the rest of it (if any) is the prefix of the object keys or the blob
  /// names: "files/platformus" stores "2026/12/03/k3f9x2qa-photo.jpg" in "files" as
  /// "platformus/2026/12/03/k3f9x2qa-photo.jpg", so the bucket or container can be shared.
  /// </summary>
  public string? RootPath { get; set; }

  /// <summary>
  /// Remote storage address. For S3, the endpoint of Amazon S3 in the region of the bucket (e.g.
  /// "https://s3.eu-central-1.amazonaws.com") or of a compatible service (e.g. "http://localhost:9000" of MinIO), the
  /// region of the environment (e.g. the "AWS_REGION" variable) is used if it's not set. For Azure Blob Storage, the
  /// address of the account (e.g. "http://127.0.0.1:10000/devstoreaccount1" of Azurite),
  /// "https://{Identifier}.blob.core.windows.net" is used if it's not set.
  /// Not used by the file system storage.
  /// </summary>
  public string? Origin { get; set; }

  /// <summary>
  /// Remote storage identifier: the access key ID (S3) or the account name (Azure Blob Storage). Without
  /// <see cref="Secret"/>, the credentials of the environment are used (e.g. an IAM role or a managed identity).
  /// Not used by the file system storage.
  /// </summary>
  public string? Identifier { get; set; }

  /// <summary>
  /// Remote storage secret: the secret access key (S3) or the account key (Azure Blob Storage).
  /// Not used by the file system storage.
  /// Keep it out of the source code (e.g. in user secrets or environment variables).
  /// </summary>
  public string? Secret { get; set; }

  /// <summary>
  /// Maximum size of an uploaded file in bytes (100 MB by default). The web server can have its own limit (e.g.
  /// <c>maxAllowedContentLength</c> of IIS), it must be at least the same. The admin panel has the same setting
  /// (<c>Files:MaxFileSize</c>), so it doesn't upload the files the API would reject.
  /// </summary>
  public long MaxFileSize { get; set; } = 100 * 1024 * 1024;

  /// <summary>
  /// Extensions of the files that can be uploaded (e.g. "jpg", "pdf"), any if it's empty (by default). It's for all the
  /// uploads, including the file manager and the API, so the extensions of the file members and of the forms must be
  /// among these ones.
  /// </summary>
  public List<string> FileExtensions { get; set; } = [];

  /// <summary>
  /// How long a temporary file (uploaded for an object that isn't saved yet) is kept (one day by default, e.g.
  /// "1.00:00:00"). The file is moved to its folder when the object is saved, so the ones that are left are abandoned.
  /// </summary>
  public TimeSpan TemporaryFileLifetime { get; set; } = TimeSpan.FromDays(1);

  /// <summary>
  /// How long a token of a private file is valid (one hour by default, e.g. "01:00:00"). The tokens are issued with
  /// each response of the API, so it only limits how long a link to a private file works if it's copied or leaked.
  /// </summary>
  public TimeSpan TokenLifetime { get; set; } = TimeSpan.FromHours(1);

  /// <summary>
  /// Checks <see cref="BaseUrl"/>: it's an absolute HTTP or HTTPS URL without a query or a fragment.
  /// </summary>
  /// <returns><c>true</c> if the URL can be used.</returns>
  public bool IsBaseUrlValid()
  {
    return Uri.TryCreate(this.BaseUrl, UriKind.Absolute, out Uri? uri) && (uri.Scheme == Uri.UriSchemeHttp || uri.Scheme == Uri.UriSchemeHttps) &&
      string.IsNullOrEmpty(uri.Query) && string.IsNullOrEmpty(uri.Fragment);
  }

  /// <summary>
  /// Checks whether a file can be uploaded by the extension of its name (see <see cref="FileExtensions"/>).
  /// </summary>
  /// <param name="filename">Name of the file (e.g. "photo.jpg").</param>
  /// <returns><c>true</c> if the extension is allowed.</returns>
  public bool IsFileExtensionAllowed(string filename)
  {
    string extension = Path.GetExtension(filename).TrimStart('.');

    return this.FileExtensions.Count == 0 || this.FileExtensions.Any(e => string.Equals(e.Trim().TrimStart('.'), extension, StringComparison.OrdinalIgnoreCase));
  }

  /// <summary>
  /// Checks <see cref="TokenLifetime"/>: it's positive and not longer than <see cref="MaximumTokenLifetime"/>.
  /// </summary>
  /// <returns><c>true</c> if the lifetime can be used.</returns>
  public bool IsTokenLifetimeValid()
  {
    return this.TokenLifetime > TimeSpan.Zero && this.TokenLifetime <= MaximumTokenLifetime;
  }
}
