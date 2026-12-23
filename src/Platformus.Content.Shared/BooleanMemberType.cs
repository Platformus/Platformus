// SPDX-FileCopyrightText: Dmitry Sikorsky <dmitry@sikorsky.pro>
// SPDX-License-Identifier: Apache-2.0

using System.Text.Json;

namespace Platformus.Content.Shared;

/// <summary>
/// Member type with Boolean values (yes or no, see <see cref="MemberValueKind.Boolean"/>).
/// </summary>
public class BooleanMemberType : MemberType
{
  /// <inheritdoc/>
  public override MemberValueKind ValueKind => MemberValueKind.Boolean;

  /// <inheritdoc/>
  public override bool IsFilterable => true;

  /// <inheritdoc/>
  public override bool IsSortable => true;

  /// <inheritdoc/>
  /// <remarks>The flag is set by "true" (e.g. the value of a checkbox), any other text clears it.</remarks>
  public override bool TryParse(string text, out object? value)
  {
    value = text == "true";
    return true;
  }

  /// <inheritdoc/>
  public override bool TryRead(JsonElement json, out object? value)
  {
    value = json.ValueKind == JsonValueKind.True ? 1m : json.ValueKind == JsonValueKind.False ? 0m : null;
    return value != null || json.ValueKind == JsonValueKind.Null;
  }

  /// <inheritdoc/>
  /// <remarks>The value is <c>false</c> if it isn't set.</remarks>
  public override object? Write(object? value) => value is decimal number && number == 1;
}
