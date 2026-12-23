// SPDX-FileCopyrightText: Dmitry Sikorsky <dmitry@sikorsky.pro>
// SPDX-License-Identifier: Apache-2.0

using Magicalizer.Data.Entities.Abstractions;
using Platformus.Core.Data.Entities;

namespace Platformus.Content.Data.Entities;

/// <summary>
/// Form localization for one culture.
/// </summary>
public class LocalizedForm : IEntity<int, int>
{
  /// <summary>
  /// ID of the localized form.
  /// </summary>
  public int FormId { get; set; }

  /// <summary>
  /// ID of the culture (e.g. "en").
  /// </summary>
  public string CultureId { get; set; } = null!;

  /// <summary>
  /// Title of the submit button in this culture (e.g. "Send"), or <c>null</c> for the default one of the site.
  /// </summary>
  public string? SubmitButtonTitle { get; set; }

  /// <summary>
  /// Localized form.
  /// </summary>
  public virtual Form? Form { get; set; }

  /// <summary>
  /// Culture of the localization.
  /// </summary>
  public virtual Culture? Culture { get; set; }
}
