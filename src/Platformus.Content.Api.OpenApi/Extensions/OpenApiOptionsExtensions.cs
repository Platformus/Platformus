// SPDX-FileCopyrightText: Dmitry Sikorsky <dmitry@sikorsky.pro>
// SPDX-License-Identifier: Apache-2.0

using Microsoft.AspNetCore.OpenApi;

namespace Platformus.Content.Api.OpenApi.Extensions;

/// <summary>
/// Description of the content API in the OpenAPI documents of the app.
/// </summary>
public static class OpenApiOptionsExtensions
{
  /// <summary>
  /// Describes the content API in the document: the objects of each class of the data model get their own paths
  /// (e.g. "/api/v1/objects/products"), schemas, and filter parameters instead of the general ones. It's added
  /// after the core API (see <c>AddPlatformusCoreApi</c>):
  /// <c>services.AddOpenApi(options => options.AddPlatformusCoreApi().AddPlatformusContentApi())</c>.
  /// The document describes all the classes, so the app decides who can get it (e.g. by
  /// <c>app.MapOpenApi().RequireAuthorization()</c>).
  /// </summary>
  /// <param name="options">Options of the OpenAPI document.</param>
  /// <returns>The options, so the other modules can be added.</returns>
  public static OpenApiOptions AddPlatformusContentApi(this OpenApiOptions options)
  {
    options.AddDocumentTransformer<ObjectsTransformer>();
    return options;
  }
}
