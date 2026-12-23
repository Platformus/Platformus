// SPDX-FileCopyrightText: Dmitry Sikorsky <dmitry@sikorsky.pro>
// SPDX-License-Identifier: Apache-2.0

namespace Platformus.Content.Api.Dto;

/// <summary>
/// API method of a <see cref="DataModelClass"/> enabled for everyone or by a policy (see <see cref="ClassApiMethod"/>).
/// </summary>
public class DataModelApiMethod
{
  /// <summary>
  /// HTTP method (e.g. "GET").
  /// </summary>
  public string? Method { get; set; }

  /// <summary>
  /// Policy the users must satisfy, or null if anyone is allowed.
  /// </summary>
  public string? PolicyName { get; set; }
}
