// SPDX-FileCopyrightText: Dmitry Sikorsky <dmitry@sikorsky.pro>
// SPDX-License-Identifier: Apache-2.0

using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Options;
using Microsoft.Net.Http.Headers;
using Platformus.Core.Domain.Services.Abstractions;
using Platformus.Core.Domain.Services.Abstractions.FileStorage;
using Platformus.Core.Domain.Services.FileStorage;
using Platformus.Core.Shared;
using DirectoryNotFoundException = Platformus.Core.Domain.Services.Abstractions.FileStorage.DirectoryNotFoundException;
using File = Platformus.Core.Domain.Models.File;
using FileNotFoundException = Platformus.Core.Domain.Services.Abstractions.FileStorage.FileNotFoundException;

namespace Platformus.Files;

// Delivers the files by their IDs and names (e.g. "/files/k3f9x2qa/red-sneakers.jpg"), reading their content from the
// storage by its own path (see File.StorageFilepath), the private ones only with the tokens (see FileTokenService, the
// database is asked each time, so a file is closed at once). The storage can be anywhere (e.g. outside the web root or
// in a cloud), as the files are read through it. The content of a file never changes, so the storage is called only to
// read it (it's one request to a cloud). The images can be resized and cropped (see ImageRequest).
internal static class FileHandler
{
  // The files of these types could run scripts if they were opened directly, so they are downloaded instead
  // (they are still shown by the img elements etc.).
  private static readonly string[] DownloadedContentTypes = ["text/html", "application/xhtml+xml", "image/svg+xml", "text/xml", "application/xml", "text/javascript", "application/javascript"];

  // The images are processed in the memory and it takes the CPU, so the number of the images processed at the same time
  // is limited.
  private static readonly SemaphoreSlim ProcessingSemaphore = new SemaphoreSlim(Environment.ProcessorCount);

  /// <summary>
  /// Delivers the file, or the processed image if the query has the parameters (e.g. "?w=300&amp;h=200").
  /// A file has only one URL: the name must be its current one (it's not found by another one, e.g. the old one after
  /// renaming). A public file is cached for long, as its content never changes and its URL is never another file's.
  /// </summary>
  /// <param name="id">ID of the file (e.g. "k3f9x2qa").</param>
  /// <param name="name">Name of the file (e.g. "photo.jpg").</param>
  /// <param name="httpContext">HTTP context of the request.</param>
  /// <param name="fileStorage">File storage.</param>
  /// <param name="imageProcessor">Image processor.</param>
  /// <param name="imageOptions">Image options.</param>
  /// <param name="fileService">Service that finds the file by its ID.</param>
  /// <param name="fileTokenService">Service that checks the tokens of the private files.</param>
  /// <param name="imageUrlSigner">Service that checks the signatures of the processed images.</param>
  /// <param name="cancellationToken">Token to cancel the request.</param>
  /// <returns>
  /// File (with the range support), 404 if it isn't in the database or in the storage, or it's private and the token is
  /// missing or invalid, or 400 if the image parameters are invalid (or they aren't a preset size without the
  /// signature).
  /// </returns>
  public static async Task<IResult> GetFileAsync(string id, string name, HttpContext httpContext, IFileStorage fileStorage, IImageProcessor imageProcessor, IOptions<ImageOptions> imageOptions, IFileService fileService, FileTokenService fileTokenService, ImageUrlSigner imageUrlSigner, CancellationToken cancellationToken)
  {
    if (!FileIds.IsValid(id))
      return Results.NotFound();

    // The content is read by its path in the storage the file has (the URL only finds the file), so the client can't
    // point to anything else. A private file without a valid token doesn't exist for the client.
    File? file = await fileService.GetByIdAsync(id, cancellationToken: cancellationToken);

    if (file?.StorageFilepath == null || file.Name != name || (file.IsPrivate && !fileTokenService.IsValid(file.Id, httpContext.Request.Query["token"])))
      return Results.NotFound();

    if (!ImageRequest.TryParse(httpContext.Request.Query, imageOptions.Value.MaxSize, out ImageRequest? imageRequest))
      return Results.BadRequest();

    // Only a preset size can be requested without the signature of the server (e.g. a frontend app builds the URL), so
    // the cache and the CPU can't be loaded with the endless combinations.
    if (imageRequest != null && !imageOptions.Value.IsPreset(imageRequest) &&
      !imageUrlSigner.IsValid(file.Id, imageRequest.Width, imageRequest.Height, imageRequest.Fit == ImageFit.Contain, imageRequest.GetCropText(), httpContext.Request.Query["s"]))
      return Results.BadRequest();

    // The type is detected by the extension the file is uploaded with (see FileService), so a renamed file (e.g.
    // "photo.html") is still delivered as what it is.
    string contentType = file.ContentType ?? "application/octet-stream";

    // The files that can't be resized (e.g. the SVG images or the PDFs) are delivered as they are, without trying to
    // process them on each request.
    if (!ImageTypes.IsResizable(contentType))
      imageRequest = null;

    IFileProxy fileProxy = fileStorage.CreateFileProxy(file.StorageFilepath);
    Stream content;

    try
    {
      content = imageRequest == null ? await fileProxy.ReadStreamAsync(cancellationToken) : await GetImageAsync(fileStorage, fileProxy, imageRequest, imageProcessor, cancellationToken);
    }

    // The content is lost (e.g. the storage is restored from an older backup).
    catch (Exception e) when (e is FileNotFoundException or DirectoryNotFoundException)
    {
      return Results.NotFound();
    }

    // The crop area is outside the image.
    catch (ArgumentException)
    {
      return Results.BadRequest();
    }

    // The private files aren't kept by the shared caches (e.g. a proxy or a CDN), their URLs with the tokens aren't
    // sent to the sites their links lead to (e.g. the ones of a PDF), and they aren't indexed if such a URL is
    // published. A public file is cached for a year, as its URL is always the same content.
    httpContext.Response.Headers.CacheControl = file.IsPrivate ? "private, no-cache" : "public, max-age=31536000, immutable";

    if (file.IsPrivate)
    {
      httpContext.Response.Headers["Referrer-Policy"] = "no-referrer";
      httpContext.Response.Headers["X-Robots-Tag"] = "noindex";
    }

    httpContext.Response.Headers.XContentTypeOptions = "nosniff";

    // The files are delivered from the domain of the site by default, so a file can't run scripts there even if it's
    // opened directly (the images are still shown by the img elements). A PDF has no policy, as the PDF viewers of the
    // browsers don't work with it (Chrome doesn't show a PDF in the sandbox, Safari doesn't show it with any policy),
    // and its scripts run in the viewer, not on the site.
    if (contentType != "application/pdf")
      httpContext.Response.Headers.ContentSecurityPolicy = "default-src 'none'; style-src 'unsafe-inline'; sandbox";

    // The content never changes, so the ETag is the ID of the file, and the time it's uploaded is its modification
    // time. The processed image depends only on the original one (and the URL that is different for each processing),
    // so it has the same ETag and modification time: it's revalidated by the browsers in the same way.
    return Results.Stream(
      content,
      contentType,
      DownloadedContentTypes.Contains(contentType) ? file.Name : null,
      new DateTimeOffset(file.Created, TimeSpan.Zero),
      new EntityTagHeaderValue($"\"{file.Id}\""),
      enableRangeProcessing: true
    );
  }

  // Returns the processed image from the cache, or processes it and saves it there. The image with the content
  // "2026/12/03/k3f9x2qa-photo.jpg" processed by "?w=300&h=200" is cached as
  // ".cache/2026/12/03/k3f9x2qa-photo.jpg/w300-h200-cover.jpg", so all the processed images of a file can be deleted
  // together. The images that can't be processed (e.g. the corrupted or too large ones) are returned as they are. An
  // ArgumentException is thrown if the crop area is outside the image.
  private static async Task<Stream> GetImageAsync(IFileStorage fileStorage, IFileProxy fileProxy, ImageRequest request, IImageProcessor imageProcessor, CancellationToken cancellationToken)
  {
    string cachePath = $"{StoragePaths.Cache}/{fileProxy.RelativePath}/{fileProxy.Filename}";
    string cachedFilename = request.GetCachedFilename(Path.GetExtension(fileProxy.Filename));
    IFileProxy cachedFileProxy = fileStorage.CreateFileProxy(cachePath, cachedFilename);
    Stream? cachedImage = await TryReadCachedImageAsync(cachedFileProxy, cancellationToken);

    if (cachedImage != null)
      return cachedImage;

    await ProcessingSemaphore.WaitAsync(cancellationToken);

    try
    {
      // The same image could be processed by another request while this one was waiting.
      cachedImage = await TryReadCachedImageAsync(cachedFileProxy, cancellationToken);

      if (cachedImage != null)
        return cachedImage;

      MemoryStream? image;

      using (Stream input = await fileProxy.ReadStreamAsync(cancellationToken))
        image = await imageProcessor.ProcessAsync(input, request, cancellationToken);

      if (image == null)
        return await fileProxy.ReadStreamAsync(cancellationToken);

      // The image is processed already, so it's cached even if the request is aborted.
      await TrySaveCachedImageAsync(fileStorage, cachePath, cachedFilename, image, CancellationToken.None);
      image.Position = 0;
      return image;
    }

    finally
    {
      ProcessingSemaphore.Release();
    }
  }

  // Opens the cached image, or returns null if it isn't cached (yet, or the cache was cleared).
  private static async Task<Stream?> TryReadCachedImageAsync(IFileProxy cachedFileProxy, CancellationToken cancellationToken)
  {
    try
    {
      return await cachedFileProxy.ReadStreamAsync(cancellationToken);
    }

    catch (FileStorageException)
    {
      return null;
    }
  }

  // Saves the image to the cache. It's written to a temporary file first and then renamed, so the other requests never
  // read a partially written image. If it can't be saved (e.g. another request has just cached it), it isn't cached.
  private static async Task TrySaveCachedImageAsync(IFileStorage fileStorage, string cachePath, string cachedFilename, MemoryStream image, CancellationToken cancellationToken)
  {
    IFileProxy temporaryFileProxy = fileStorage.CreateFileProxy(cachePath, $"{cachedFilename}.{Guid.NewGuid():N}.tmp");

    try
    {
      image.Position = 0;
      await temporaryFileProxy.WriteStreamAsync(image, cancellationToken);

      await temporaryFileProxy.MoveAsync(cachePath, cachedFilename, cancellationToken);
    }

    catch (FileStorageException)
    {
      try
      {
        if (await temporaryFileProxy.ExistsAsync(CancellationToken.None))
          await temporaryFileProxy.DeleteAsync(CancellationToken.None);
      }

      catch (FileStorageException)
      {
      }
    }
  }
}
