// SPDX-FileCopyrightText: Dmitry Sikorsky <dmitry@sikorsky.pro>
// SPDX-License-Identifier: Apache-2.0

using Magicalizer.Data.Entities.Abstractions;

namespace Platformus.Content.Data.Entities;

/// <summary>
/// Form (e.g. feedback form).
/// </summary>
public class Form : IEntity<int>
{
  /// <summary>
  /// Form ID.
  /// </summary>
  public int Id { get; set; }

  /// <summary>
  /// Display name.
  /// </summary>
  public string Name { get; set; } = null!;

  /// <summary>
  /// Unique code (e.g. "Feedback").
  /// </summary>
  public string Code { get; set; } = null!;

  /// <summary>
  /// URL the visitor is redirected to after the form is submitted (e.g. "/thank-you"), or <c>null</c> to stay on the
  /// page (it shows the message then).
  /// </summary>
  public string? RedirectUrl { get; set; }

  /// <summary>
  /// Localizations of the form.
  /// </summary>
  public virtual ICollection<LocalizedForm>? LocalizedForms { get; set; }

  /// <summary>
  /// Fields of the form.
  /// </summary>
  public virtual ICollection<Field>? Fields { get; set; }
}
