// SPDX-FileCopyrightText: Dmitry Sikorsky <dmitry@sikorsky.pro>
// SPDX-License-Identifier: Apache-2.0

using Microsoft.AspNetCore.Authorization;

namespace Platformus.Content.Api.Authorization;

/// <summary>
/// Requirement satisfied if the API method is enabled for the class (of the objects API, see
/// <see cref="ClassApiMethodAuthorizationHandler"/>).
/// </summary>
public class ClassApiMethodRequirement : IAuthorizationRequirement
{
  /// <summary>
  /// API method, one of <see cref="Shared.ApiMethods"/>.
  /// </summary>
  public string Method { get; }

  /// <summary>
  /// Creates the requirement.
  /// </summary>
  /// <param name="method">API method, one of <see cref="Shared.ApiMethods"/>.</param>
  public ClassApiMethodRequirement(string method)
  {
    this.Method = method;
  }
}
