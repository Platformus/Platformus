// SPDX-FileCopyrightText: Dmitry Sikorsky <dmitry@sikorsky.pro>
// SPDX-License-Identifier: Apache-2.0

using System.Globalization;
using System.Text.Json;

namespace Platformus.Content.Shared;

/// <summary>
/// Member type with decimal values (see <see cref="MemberValueKind.Decimal"/>).
/// </summary>
public class DecimalMemberType : MemberType
{
  /// <inheritdoc/>
  public override MemberValueKind ValueKind => MemberValueKind.Decimal;

  /// <inheritdoc/>
  public override bool IsFilterable => true;

  /// <inheritdoc/>
  public override bool IsSortable => true;

  /// <inheritdoc/>
  /// <remarks>The number is in the invariant culture (e.g. "1,000.5").</remarks>
  public override bool TryParse(string text, out object? value)
  {
    value = decimal.TryParse(text, NumberStyles.Number, CultureInfo.InvariantCulture, out decimal number) ? number : null;
    return value != null;
  }

  /// <inheritdoc/>
  public override bool TryRead(JsonElement json, out object? value)
  {
    value = json.ValueKind == JsonValueKind.Number && json.TryGetDecimal(out decimal number) ? number : null;
    return value != null || json.ValueKind == JsonValueKind.Null;
  }

  /// <inheritdoc/>
  public override PropertyValueError? Validate(object? value, string? parameters)
  {
    if (value is not decimal number)
      return JsonParameters.GetBoolean(parameters, MemberTypeParameters.IsRequired) ? new PropertyValueError(PropertyValueError.Required) : null;

    decimal? minValue = JsonParameters.GetDecimal(parameters, MemberTypeParameters.MinValue);

    if (minValue != null && number < minValue)
      return new PropertyValueError(PropertyValueError.MinValue, minValue);

    decimal? maxValue = JsonParameters.GetDecimal(parameters, MemberTypeParameters.MaxValue);

    return maxValue != null && number > maxValue ? new PropertyValueError(PropertyValueError.MaxValue, maxValue) : null;
  }
}
