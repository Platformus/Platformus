// SPDX-FileCopyrightText: Dmitry Sikorsky <dmitry@sikorsky.pro>
// SPDX-License-Identifier: Apache-2.0

using Magicalizer.Data.Entities.Abstractions;

namespace Platformus.Core.Data.Entities;

/// <summary>
/// Group of variables stored in the database and exposed as an app configuration section (e.g. "Email"), so the
/// variables are available via <c>IConfiguration</c>.
/// </summary>
public class Configuration : IEntity<int>
{
  /// <summary>
  /// Configuration ID.
  /// </summary>
  public int Id { get; set; }

  /// <summary>
  /// Display name.
  /// </summary>
  public string Name { get; set; } = null!;

  /// <summary>
  /// Unique code, also the configuration section name (e.g. "Email").
  /// </summary>
  public string Code { get; set; } = null!;

  /// <summary>
  /// Sort order.
  /// </summary>
  public int Position { get; set; }

  /// <summary>
  /// Variables of the configuration.
  /// </summary>
  public virtual ICollection<Variable>? Variables { get; set; }
}
