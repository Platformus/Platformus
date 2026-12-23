// SPDX-FileCopyrightText: Dmitry Sikorsky <dmitry@sikorsky.pro>
// SPDX-License-Identifier: Apache-2.0

using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.OpenApi;
using Microsoft.OpenApi;

namespace Platformus.Core.Api.OpenApi;

// Describes the authentication: the access token (JWT) or the API key, both in the "Authorization: Bearer" header. The
// operations that require authorization get the security requirement and the 401 and 403 responses.
internal sealed class SecurityTransformer : IOpenApiDocumentTransformer, IOpenApiOperationTransformer
{
  public Task TransformAsync(OpenApiDocument document, OpenApiDocumentTransformerContext context, CancellationToken cancellationToken)
  {
    document.Components ??= new OpenApiComponents();
    document.Components.SecuritySchemes ??= new Dictionary<string, IOpenApiSecurityScheme>();
    document.Components.SecuritySchemes[OpenApiSecuritySchemes.Bearer] = new OpenApiSecurityScheme {
      Type = SecuritySchemeType.Http,
      Scheme = "bearer",
      BearerFormat = "JWT",
      Description = "Access token (see POST /api/v1/access-tokens) or API key (\"pfk_...\", see the credentials of a user)."
    };

    return Task.CompletedTask;
  }

  public Task TransformAsync(OpenApiOperation operation, OpenApiOperationTransformerContext context, CancellationToken cancellationToken)
  {
    IList<object> metadata = context.Description.ActionDescriptor.EndpointMetadata;

    if (!metadata.OfType<IAuthorizeData>().Any() || metadata.OfType<IAllowAnonymous>().Any()) return Task.CompletedTask;

    operation.Security ??= [];
    operation.Security.Add(new OpenApiSecurityRequirement { [new OpenApiSecuritySchemeReference(OpenApiSecuritySchemes.Bearer, context.Document)] = [] });
    operation.Responses ??= [];
    operation.Responses.TryAdd("401", new OpenApiResponse { Description = "The request isn't authenticated." });
    operation.Responses.TryAdd("403", new OpenApiResponse { Description = "The user has no permission for it." });
    return Task.CompletedTask;
  }
}
