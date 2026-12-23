// SPDX-FileCopyrightText: Dmitry Sikorsky <dmitry@sikorsky.pro>
// SPDX-License-Identifier: Apache-2.0

namespace Platformus.Core.Api.OpenApi;

/// <summary>
/// Names of the security schemes in the OpenAPI document (see
/// <see cref="Extensions.OpenApiOptionsExtensions.AddPlatformusCoreApi"/>).
/// </summary>
public static class OpenApiSecuritySchemes
{
  /// <summary>
  /// Access token (JWT) or API key in the "Authorization: Bearer" header.
  /// </summary>
  public const string Bearer = "Bearer";
}
