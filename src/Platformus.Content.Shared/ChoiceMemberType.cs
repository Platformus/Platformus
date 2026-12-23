// SPDX-FileCopyrightText: Dmitry Sikorsky <dmitry@sikorsky.pro>
// SPDX-License-Identifier: Apache-2.0

namespace Platformus.Content.Shared;

/// <summary>
/// Member type whose values are the options of the member (one or several of them). They are stored as the plain text
/// ones, but they can't differ per culture or be the object titles.
/// </summary>
public class ChoiceMemberType : TextMemberType
{
  /// <inheritdoc/>
  public override bool CanBeLocalizable => false;

  /// <inheritdoc/>
  public override bool CanBeMultiple => true;

  /// <inheritdoc/>
  public override bool CanBeTitle => false;

  /// <inheritdoc/>
  public override PropertyValueError? Validate(object? value, string? parameters)
  {
    string? option = value as string;

    if (string.IsNullOrEmpty(option))
      return JsonParameters.GetBoolean(parameters, MemberTypeParameters.IsRequired) ? new PropertyValueError(PropertyValueError.Required) : null;

    string[] options = MemberTypeParameters.ParseOptions(JsonParameters.GetString(parameters, MemberTypeParameters.Options));

    return options.Contains(option) ? null : new PropertyValueError(PropertyValueError.Option);
  }
}
