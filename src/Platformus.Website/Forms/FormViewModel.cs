// SPDX-FileCopyrightText: Dmitry Sikorsky <dmitry@sikorsky.pro>
// SPDX-License-Identifier: Apache-2.0

namespace Platformus.Website.Forms;

/// <summary>
/// Form of the site, the model of the form view (see <see cref="FormViewComponent"/>).
/// </summary>
public class FormViewModel
{
  /// <summary>
  /// Form code.
  /// </summary>
  public string Code { get; init; } = string.Empty;

  /// <summary>
  /// CSS class added to the "form" one (e.g. "contacts__form"), or <c>null</c>.
  /// </summary>
  public string? AdditionalCssClass { get; init; }

  /// <summary>
  /// Title of the submit button.
  /// </summary>
  public string SubmitButtonTitle { get; init; } = string.Empty;

  /// <summary>
  /// URL the form is submitted to (see <see cref="WebsiteOptions.FormSubmissionsPath"/>).
  /// </summary>
  public string Action { get; init; } = string.Empty;

  /// <summary>
  /// URL of the current page, the visitor returns to it after the submission.
  /// </summary>
  public string Origin { get; init; } = string.Empty;

  /// <summary>
  /// Fields.
  /// </summary>
  public IReadOnlyList<FieldViewModel> Fields { get; init; } = [];
}
