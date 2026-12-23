// SPDX-FileCopyrightText: Dmitry Sikorsky <dmitry@sikorsky.pro>
// SPDX-License-Identifier: Apache-2.0

using Magicalizer.Data.Entities.Abstractions;

namespace Platformus.Core.Data.Entities;

/// <summary>
/// Configuration variable, available in the app configuration under the "{configuration code}:{variable code}" key
/// (e.g. "Email:SmtpServer").
/// </summary>
public class Variable : IEntity<int>
{
  /// <summary>
  /// Variable ID.
  /// </summary>
  public int Id { get; set; }

  /// <summary>
  /// ID of the configuration the variable belongs to.
  /// </summary>
  public int ConfigurationId { get; set; }

  /// <summary>
  /// Display name.
  /// </summary>
  public string Name { get; set; } = null!;

  /// <summary>
  /// Code, unique within the configuration (e.g. "SmtpServer").
  /// </summary>
  public string Code { get; set; } = null!;

  /// <summary>
  /// Value of the variable.
  /// </summary>
  public string? Value { get; set; }

  /// <summary>
  /// Sort order within the configuration.
  /// </summary>
  public int Position { get; set; }

  /// <summary>
  /// Configuration the variable belongs to.
  /// </summary>
  public virtual Configuration? Configuration { get; set; }
}
