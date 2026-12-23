// SPDX-FileCopyrightText: Dmitry Sikorsky <dmitry@sikorsky.pro>
// SPDX-License-Identifier: Apache-2.0

namespace Platformus.Content.Shared;

/// <summary>
/// Member type with integer values (see <see cref="MemberValueKind.Integer"/>). They are stored as the decimal ones, so
/// it's derived from <see cref="DecimalMemberType"/>.
/// </summary>
public class IntegerMemberType : DecimalMemberType
{
  /// <inheritdoc/>
  public override MemberValueKind ValueKind => MemberValueKind.Integer;

  /// <inheritdoc/>
  public override object? Write(object? value) => value is decimal number ? (int)number : null;

  /// <inheritdoc/>
  public override PropertyValueError? Validate(object? value, string? parameters)
  {
    if (value is decimal number && number % 1 != 0)
      return new PropertyValueError(PropertyValueError.Integer);

    return base.Validate(value, parameters);
  }
}
