// SPDX-FileCopyrightText: Dmitry Sikorsky <dmitry@sikorsky.pro>
// SPDX-License-Identifier: Apache-2.0

using Magicalizer.Data.Entities.Abstractions;

namespace Platformus.Core.Data.Entities;

/// <summary>
/// File localization for one culture (e.g. the alternative text of an image).
/// </summary>
public class LocalizedFile : IEntity<string, string>
{
  /// <summary>
  /// ID of the localized file.
  /// </summary>
  public string FileId { get; set; } = null!;

  /// <summary>
  /// ID of the culture (e.g. "en").
  /// </summary>
  public string CultureId { get; set; } = null!;

  /// <summary>
  /// Alternative text of the image in this culture (e.g. for the "alt" attribute).
  /// </summary>
  public string? Alt { get; set; }

  /// <summary>
  /// Localized file.
  /// </summary>
  public virtual File? File { get; set; }

  /// <summary>
  /// Culture of the localization.
  /// </summary>
  public virtual Culture? Culture { get; set; }
}
