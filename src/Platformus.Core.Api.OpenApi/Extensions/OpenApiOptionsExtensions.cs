// SPDX-FileCopyrightText: Dmitry Sikorsky <dmitry@sikorsky.pro>
// SPDX-License-Identifier: Apache-2.0

using Microsoft.AspNetCore.OpenApi;

namespace Platformus.Core.Api.OpenApi.Extensions;

/// <summary>
/// Description of the Platformus API in the OpenAPI documents of the app.
/// </summary>
public static class OpenApiOptionsExtensions
{
  /// <summary>
  /// Describes the core API in the document: the access token and API key authentication, the tags by the resources
  /// (e.g. "Users"), the names of the filter parameters as they are passed (e.g. "name.contains"), the paging headers,
  /// and the operations listed by their paths (the summaries are the beginnings of the descriptions). The app adds the
  /// document itself, so it chooses its name, its address, and who can get it:
  /// <c>services.AddOpenApi(options => options.AddPlatformusCoreApi())</c> and <c>app.MapOpenApi()</c>.
  /// </summary>
  /// <param name="options">Options of the OpenAPI document.</param>
  /// <returns>The options, so the other modules can be added.</returns>
  public static OpenApiOptions AddPlatformusCoreApi(this OpenApiOptions options)
  {
    options.AddDocumentTransformer<SecurityTransformer>();
    options.AddOperationTransformer<SecurityTransformer>();
    options.AddOperationTransformer<FilterParametersTransformer>();
    options.AddOperationTransformer<PagingHeadersTransformer>();
    options.AddOperationTransformer<SummaryTransformer>();
    options.AddDocumentTransformer<TagsTransformer>();
    return options;
  }
}
