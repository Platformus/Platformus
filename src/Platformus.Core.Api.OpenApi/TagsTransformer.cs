// SPDX-FileCopyrightText: Dmitry Sikorsky <dmitry@sikorsky.pro>
// SPDX-License-Identifier: Apache-2.0

using Microsoft.AspNetCore.OpenApi;
using Microsoft.OpenApi;

namespace Platformus.Core.Api.OpenApi;

// The operations are grouped by the resources of their paths (e.g. "/api/v1/role-permissions" is "RolePermissions"),
// the same way for the standard and the custom controllers, instead of the controller names (the standard controllers
// of Magicalizer have the generic ones, e.g. "MagicalizedController<User>").
internal sealed class TagsTransformer : IOpenApiDocumentTransformer
{
  private const string ApiPath = "/api/";

  public Task TransformAsync(OpenApiDocument document, OpenApiDocumentTransformerContext context, CancellationToken cancellationToken)
  {
    foreach ((string path, IOpenApiPathItem pathItem) in document.Paths)
    {
      if (!path.StartsWith(ApiPath, StringComparison.Ordinal) || pathItem.Operations == null) continue;

      // The first segment after the API version (e.g. "v1").
      string? resource = path[ApiPath.Length..].Split('/', StringSplitOptions.RemoveEmptyEntries).Skip(1).FirstOrDefault();

      if (resource == null || resource.StartsWith('{')) continue;

      string tag = string.Concat(resource.Split('-').Select(w => char.ToUpperInvariant(w[0]) + w[1..]));

      foreach (OpenApiOperation operation in pathItem.Operations.Values)
        operation.Tags = new HashSet<OpenApiTagReference> { new OpenApiTagReference(tag, document) };
    }

    // The tags of the document are the ones the operations have (the replaced ones aren't used anymore).
    document.Tags = new HashSet<OpenApiTag>(
      document.Paths.Values
        .SelectMany(p => p.Operations?.Values ?? Enumerable.Empty<OpenApiOperation>())
        .SelectMany(o => o.Tags ?? new HashSet<OpenApiTagReference>())
        .Select(t => t.Name)
        .Where(n => n != null)
        .Distinct()
        .Order(StringComparer.Ordinal)
        .Select(n => new OpenApiTag { Name = n })
    );

    return Task.CompletedTask;
  }
}
