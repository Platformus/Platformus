// SPDX-FileCopyrightText: Dmitry Sikorsky <dmitry@sikorsky.pro>
// SPDX-License-Identifier: Apache-2.0

using Magicalizer.Data.Entities.Abstractions;

namespace Platformus.Content.Data.Entities;

/// <summary>
/// HTTP method of the content API enabled for a class.
/// </summary>
public class ClassApiMethod : IEntity<int, string>
{
  /// <summary>
  /// ID of the class.
  /// </summary>
  public int ClassId { get; set; }

  /// <summary>
  /// HTTP method (e.g. "GET").
  /// </summary>
  public string Method { get; set; } = null!;

  /// <summary>
  /// Authorization policy the API users must satisfy (anyone is allowed if not set).
  /// Admin panel users are allowed by their permissions anyway.
  /// </summary>
  public string? PolicyName { get; set; }

  /// <summary>
  /// Class the method is enabled for.
  /// </summary>
  public virtual Class? Class { get; set; }
}
