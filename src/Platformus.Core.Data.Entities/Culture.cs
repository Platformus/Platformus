// SPDX-FileCopyrightText: Dmitry Sikorsky <dmitry@sikorsky.pro>
// SPDX-License-Identifier: Apache-2.0

using Magicalizer.Data.Entities.Abstractions;

namespace Platformus.Core.Data.Entities;

/// <summary>
/// Language the content is localized to.
/// </summary>
public class Culture : IEntity<string>
{
  /// <summary>
  /// Two-letter ISO language code (e.g. "en").
  /// </summary>
  public string Id { get; set; } = null!;

  /// <summary>
  /// Display name (e.g. "English").
  /// </summary>
  public string Name { get; set; } = null!;

  /// <summary>
  /// Whether it's the default culture of the content: the sites and the API use it when the language of the visitor
  /// isn't supported, and the admin panel edits the content in it first. There is one default culture.
  /// </summary>
  public bool IsDefault { get; set; }
}
