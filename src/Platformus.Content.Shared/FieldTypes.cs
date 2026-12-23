// SPDX-FileCopyrightText: Dmitry Sikorsky <dmitry@sikorsky.pro>
// SPDX-License-Identifier: Apache-2.0

namespace Platformus.Content.Shared;

/// <summary>
/// Form field type IDs.
/// </summary>
public class FieldTypes
{
  /// <summary>
  /// Single-line text.
  /// </summary>
  public const string TextBox = "textBox";

  /// <summary>
  /// Multiline text.
  /// </summary>
  public const string TextArea = "textArea";

  /// <summary>
  /// Yes or no.
  /// </summary>
  public const string Checkbox = "checkbox";

  /// <summary>
  /// One of the options, as radio buttons.
  /// </summary>
  public const string RadioButtonList = "radioButtonList";

  /// <summary>
  /// One of the options, as a drop-down list.
  /// </summary>
  public const string DropDownList = "dropDownList";

  /// <summary>
  /// Uploaded file.
  /// </summary>
  public const string FileUpload = "fileUpload";

  /// <summary>
  /// Google reCAPTCHA check. It has no value of its own, the frontend sends its token.
  /// </summary>
  public const string GoogleReCaptcha = "googleReCaptcha";

  /// <summary>
  /// Cloudflare Turnstile check. It has no value of its own, the frontend sends its token.
  /// </summary>
  public const string CloudflareTurnstile = "cloudflareTurnstile";

  /// <summary>
  /// Checks whether the fields of the type have options to choose from.
  /// </summary>
  /// <param name="fieldTypeId">Field type ID.</param>
  /// <returns><c>true</c> for the radio button and drop-down lists.</returns>
  public static bool HasOptions(string? fieldTypeId) => fieldTypeId is RadioButtonList or DropDownList;

  /// <summary>
  /// Checks whether the fields of the type are the captchas (they have no values of their own).
  /// </summary>
  /// <param name="fieldTypeId">Field type ID.</param>
  /// <returns><c>true</c> for Google reCAPTCHA and Cloudflare Turnstile.</returns>
  public static bool IsCaptcha(string? fieldTypeId) => fieldTypeId is GoogleReCaptcha or CloudflareTurnstile;
}
