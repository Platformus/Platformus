// SPDX-FileCopyrightText: Dmitry Sikorsky <dmitry@sikorsky.pro>
// SPDX-License-Identifier: Apache-2.0

using Magicalizer.Data.Entities.Abstractions;

namespace Platformus.Content.Data.Entities;

/// <summary>
/// Handler of the submissions of a form (e.g. sends them by email). The handlers of a form are run one by one.
/// </summary>
public class FormHandler : IEntity<int>
{
  /// <summary>
  /// Handler ID.
  /// </summary>
  public int Id { get; set; }

  /// <summary>
  /// ID of the form.
  /// </summary>
  public int FormId { get; set; }

  /// <summary>
  /// Full name of the C# class of the handler (e.g. "Platformus.Content.Domain.Services.FormSubmissions.EmailFormHandler").
  /// </summary>
  public string CSharpClassName { get; set; } = null!;

  /// <summary>
  /// Parameters of the handler as a JSON object (e.g. {"recipients":"info@example.com"}).
  /// </summary>
  public string? Parameters { get; set; }

  /// <summary>
  /// Order the handlers of the form are run in.
  /// </summary>
  public int Position { get; set; }

  /// <summary>
  /// Form the handler belongs to.
  /// </summary>
  public virtual Form? Form { get; set; }
}
