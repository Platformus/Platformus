// SPDX-FileCopyrightText: Dmitry Sikorsky <dmitry@sikorsky.pro>
// SPDX-License-Identifier: Apache-2.0

using Platformus.Content.Shared;

namespace Platformus.Content.Domain.Models;

/// <summary>
/// Checks a property value against its member parameters. Used by both the server and the admin panel.
/// </summary>
public static class PropertyValueValidator
{
  /// <summary>
  /// Validates a single value by its member type (see <see cref="MemberType.Validate"/>). For a localizable
  /// member, each localization is validated separately. The value of an image or file member is passed as
  /// <paramref name="stringValue"/>: the path (or the name) of its file. For a member that can have several values (see
  /// <see cref="MemberTypes.CanBeMultiple"/>), each value is validated separately, and their number is checked by
  /// <see cref="ValidateCount"/>.
  /// </summary>
  /// <param name="memberTypeId">Member type ID.</param>
  /// <param name="parameters">Member parameters.</param>
  /// <param name="stringValue">Value of a text, image, or file member.</param>
  /// <param name="decimalValue">Value of a flag or number member.</param>
  /// <param name="dateTimeValue">Value of a date member.</param>
  /// <returns>Error, or <c>null</c> if the value is valid or the member type is unknown.</returns>
  public static PropertyValueError? Validate(string? memberTypeId, string? parameters, string? stringValue, decimal? decimalValue, DateTime? dateTimeValue)
  {
    MemberType? memberType = MemberTypes.Get(memberTypeId);

    if (memberType == null)
      return null;

    object? value = memberType.ValueKind switch {
      MemberValueKind.Boolean or MemberValueKind.Integer or MemberValueKind.Decimal => decimalValue,
      MemberValueKind.DateTime => dateTimeValue,
      _ => stringValue
    };

    return memberType.Validate(value, parameters);
  }

  /// <summary>
  /// Checks the number of the values of a member that can have several ones (see
  /// <see cref="MemberTypes.CanBeMultiple"/>): at least one if the member is required, only one if it isn't multiple,
  /// and the maximum number otherwise.
  /// </summary>
  /// <param name="parameters">Member parameters.</param>
  /// <param name="count">Number of the values.</param>
  /// <returns>Error, or <c>null</c> if the number is valid.</returns>
  public static PropertyValueError? ValidateCount(string? parameters, int count)
  {
    if (count == 0)
      return JsonParameters.GetBoolean(parameters, MemberTypeParameters.IsRequired) ? new PropertyValueError(PropertyValueError.Required) : null;

    if (!JsonParameters.GetBoolean(parameters, MemberTypeParameters.IsMultiple))
      return count > 1 ? new PropertyValueError(PropertyValueError.Multiple) : null;

    int? maxCount = JsonParameters.GetInteger(parameters, MemberTypeParameters.MaxCount);

    return maxCount != null && count > maxCount ? new PropertyValueError(PropertyValueError.MaxCount, maxCount) : null;
  }
}
