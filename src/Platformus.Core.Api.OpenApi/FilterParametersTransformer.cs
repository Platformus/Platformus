// SPDX-FileCopyrightText: Dmitry Sikorsky <dmitry@sikorsky.pro>
// SPDX-License-Identifier: Apache-2.0

using Microsoft.AspNetCore.OpenApi;
using Microsoft.OpenApi;

namespace Platformus.Core.Api.OpenApi;

// The filter parameters are described by the properties of the filter types (e.g. "Name.Contains"), while they are
// passed in lower case (e.g. "name.contains"), as the other query parameters, so they are renamed.
internal sealed class FilterParametersTransformer : IOpenApiOperationTransformer
{
  public Task TransformAsync(OpenApiOperation operation, OpenApiOperationTransformerContext context, CancellationToken cancellationToken)
  {
    foreach (OpenApiParameter parameter in operation.Parameters?.OfType<OpenApiParameter>() ?? [])
    {
      if (parameter.In == ParameterLocation.Query && parameter.Name?.Contains('.') == true)
        parameter.Name = parameter.Name.ToLowerInvariant();
    }

    return Task.CompletedTask;
  }
}
