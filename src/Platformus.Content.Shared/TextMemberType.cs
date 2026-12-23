// SPDX-FileCopyrightText: Dmitry Sikorsky <dmitry@sikorsky.pro>
// SPDX-License-Identifier: Apache-2.0

using System.Text.Json;

namespace Platformus.Content.Shared;

/// <summary>
/// Member type with plain text values (e.g. single-line text, see <see cref="MemberValueKind.Text"/>).
/// </summary>
public class TextMemberType : MemberType
{
  /// <inheritdoc/>
  public override MemberValueKind ValueKind => MemberValueKind.Text;

  /// <inheritdoc/>
  public override bool CanBeLocalizable => true;

  /// <inheritdoc/>
  public override bool CanBeTitle => true;

  /// <inheritdoc/>
  public override bool IsFilterable => true;

  /// <inheritdoc/>
  public override bool IsSortable => true;

  /// <inheritdoc/>
  public override bool TryRead(JsonElement json, out object? value)
  {
    value = json.ValueKind == JsonValueKind.String ? json.GetString() : null;
    return value != null || json.ValueKind == JsonValueKind.Null;
  }

  /// <inheritdoc/>
  public override PropertyValueError? Validate(object? value, string? parameters)
  {
    string? text = value as string;

    if (string.IsNullOrWhiteSpace(text))
      return JsonParameters.GetBoolean(parameters, MemberTypeParameters.IsRequired) ? new PropertyValueError(PropertyValueError.Required) : null;

    int? maxLength = JsonParameters.GetInteger(parameters, MemberTypeParameters.MaxLength);

    return maxLength != null && text.Length > maxLength ? new PropertyValueError(PropertyValueError.MaxLength, maxLength) : null;
  }
}
