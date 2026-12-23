// SPDX-FileCopyrightText: Dmitry Sikorsky <dmitry@sikorsky.pro>
// SPDX-License-Identifier: Apache-2.0

using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;
using Platformus.Core.Domain.Services.FileStorage;
using Platformus.Core.Shared;

namespace Platformus.Files.Extensions;

/// <summary>
/// Registration of the file delivery endpoints.
/// </summary>
public static class EndpointRouteBuilderExtensions
{
  /// <summary>
  /// Maps the delivery of the files from the storage by their IDs and names at the path of
  /// <see cref="FileStorageOptions.BaseUrl"/>: e.g. "/files/k3f9x2qa/red-sneakers.jpg" for "https://example.com/files",
  /// or "/k3f9x2qa/red-sneakers.jpg" for "https://files.example.com" (a separate application that delivers the files).
  /// The file delivery services must be registered (see <see cref="ServiceCollectionExtensions.AddPlatformusFiles"/>),
  /// as well as the services of Platformus and their database, as it's asked whether a file is private.
  /// The images can be resized and cropped by the query parameters, e.g.
  /// "/files/k3f9x2qa/photo.jpg?w=300&amp;h=200&amp;fit=contain&amp;crop=0,0,800,600" (see <see cref="ImageRequest"/>
  /// and <see cref="ImageOptions"/>, the "Images" configuration section), the processed images are cached in the storage.
  /// </summary>
  /// <param name="endpoints">Endpoint route builder.</param>
  /// <returns>Endpoint convention builder (e.g. to add the rate limiting).</returns>
  public static IEndpointConventionBuilder MapPlatformusFiles(this IEndpointRouteBuilder endpoints)
  {
    string basePath = endpoints.ServiceProvider.GetRequiredService<FileUrlBuilder>().BasePath.TrimEnd('/');

    // The metadata describes the endpoint in the API documents (e.g. OpenAPI) if the app has them.
    return endpoints.MapGet($"{basePath}/{{id:length({FileIds.Length})}}/{{name}}", FileHandler.GetFileAsync)
      .AllowAnonymous()
      .WithTags("Files")
      .WithSummary("Gets a file of the storage by its ID and name.")
      .WithDescription(
        "An image can be resized and cropped by the query parameters: \"w\" and \"h\" (the width and the height in pixels, " +
        "if only one is set, the other one keeps the proportions), \"fit\" (\"cover\" by default or \"contain\", if both " +
        "of the sizes are set) and \"crop\" (the area of the original image, \"x,y,width,height\" in pixels, that is cut out " +
        "before resizing). The images are never enlarged."
      );
  }
}
