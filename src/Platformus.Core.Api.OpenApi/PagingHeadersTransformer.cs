// SPDX-FileCopyrightText: Dmitry Sikorsky <dmitry@sikorsky.pro>
// SPDX-License-Identifier: Apache-2.0

using Microsoft.AspNetCore.OpenApi;
using Microsoft.OpenApi;

namespace Platformus.Core.Api.OpenApi;

// The lists (the GET operations with the "offset" and "limit" parameters) return the paging in the headers.
internal sealed class PagingHeadersTransformer : IOpenApiOperationTransformer
{
  private static readonly (string Name, string Description)[] Headers = [
    ("Paging-Total-Count", "Total number of the items that match the filters."),
    ("Paging-Offset", "Number of the skipped items (if the offset is set)."),
    ("Paging-Limit", "Maximum number of the items (if the limit is set).")
  ];

  public Task TransformAsync(OpenApiOperation operation, OpenApiOperationTransformerContext context, CancellationToken cancellationToken)
  {
    if (context.Description.HttpMethod != "GET" || operation.Responses?.TryGetValue("200", out IOpenApiResponse? response) != true || response is not OpenApiResponse okResponse)
      return Task.CompletedTask;

    List<string?> parameters = operation.Parameters?.Select(p => p.Name).ToList() ?? [];

    if (!parameters.Contains("offset") || !parameters.Contains("limit")) return Task.CompletedTask;

    okResponse.Headers ??= new Dictionary<string, IOpenApiHeader>();

    foreach ((string name, string description) in Headers)
      okResponse.Headers[name] = new OpenApiHeader { Description = description, Schema = new OpenApiSchema { Type = JsonSchemaType.Integer } };

    return Task.CompletedTask;
  }
}
