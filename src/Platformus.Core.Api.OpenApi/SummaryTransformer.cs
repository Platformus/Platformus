// SPDX-FileCopyrightText: Dmitry Sikorsky <dmitry@sikorsky.pro>
// SPDX-License-Identifier: Apache-2.0

using Microsoft.AspNetCore.OpenApi;
using Microsoft.OpenApi;

namespace Platformus.Core.Api.OpenApi;

// The summaries of the documented actions (from their XML documentation) become the beginning of their descriptions,
// so all the operations are listed by their paths, as the standard ones of Magicalizer (they have no summaries).
internal sealed class SummaryTransformer : IOpenApiOperationTransformer
{
  public Task TransformAsync(OpenApiOperation operation, OpenApiOperationTransformerContext context, CancellationToken cancellationToken)
  {
    if (string.IsNullOrEmpty(operation.Summary)) return Task.CompletedTask;

    operation.Description = string.IsNullOrEmpty(operation.Description) ? operation.Summary : $"{operation.Summary}\n\n{operation.Description}";
    operation.Summary = null;
    return Task.CompletedTask;
  }
}
