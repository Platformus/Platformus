// SPDX-FileCopyrightText: Dmitry Sikorsky <dmitry@sikorsky.pro>
// SPDX-License-Identifier: Apache-2.0

using System.Collections;
using System.Globalization;
using System.Reflection;
using Magicalizer.Filters.Abstractions;

namespace Platformus.Core.Admin.Extensions;

/// <summary>
/// Extensions of the filters.
/// </summary>
public static class FilterExtensions
{
  /// <summary>
  /// Converts the filter to query parameters with lowercase dot-separated paths (e.g. "name.contains=abc").
  /// The properties that aren't set and the ones with <c>[IgnoreFilter]</c> are skipped.
  /// </summary>
  /// <param name="filter">Filter to convert.</param>
  /// <returns>Query string without the leading "?".</returns>
  public static string ToQueryString(this IFilter filter)
  {
    IList<string> parameters = [];

    BuildQueryString(filter, [], parameters);
    return string.Join('&', parameters);
  }

  private static void BuildQueryString(IFilter filter, string[] propertyPath, IList<string> parameters)
  {
    foreach (PropertyInfo property in filter.GetType().GetProperties())
    {
      if (property.IsDefined(typeof(IgnoreFilterAttribute), inherit: false)) continue;

      object? propertyValue = property.GetValue(filter);

      if (propertyValue == null) continue;

      string[] currentPropertyPath = [.. propertyPath, property.Name];

      if (IsValue(property))
      {
        string name = string.Join('.', currentPropertyPath).ToLowerInvariant();

        // A collection (e.g. the values of In) is passed as a repeated parameter ("id.in=3&id.in=7").
        IEnumerable<object> values = propertyValue is IEnumerable enumerable and not string ? enumerable.Cast<object>() : [propertyValue];

        foreach (object value in values)
          parameters.Add($"{name}={Uri.EscapeDataString(FormatValue(value))}");
      }

      else if (IsFilter(property))
        BuildQueryString((propertyValue as IFilter)!, currentPropertyPath, parameters);

      // A collection of the filters (e.g. "any" of EnumerableFilter) is passed by its filters with the same path
      // ("localizedproducts.any.name.contains=pep").
      else if (propertyValue is IEnumerable<IFilter> filters)
      {
        foreach (IFilter elementFilter in filters)
          BuildQueryString(elementFilter, currentPropertyPath, parameters);
      }
    }
  }

  private static bool IsValue(PropertyInfo property)
  {
    Type type = Nullable.GetUnderlyingType(property.PropertyType) ?? property.PropertyType;

    return new Type[] {
      typeof(bool), typeof(byte), typeof(short), typeof(int), typeof(long), typeof(float), typeof(double), typeof(decimal), typeof(string), typeof(Guid), typeof(DateTime),
      typeof(IEnumerable<byte>), typeof(IEnumerable<short>), typeof(IEnumerable<int>), typeof(IEnumerable<long>), typeof(IEnumerable<float>), typeof(IEnumerable<double>), typeof(IEnumerable<decimal>), typeof(IEnumerable<string>), typeof(IEnumerable<Guid>),
    }.Contains(type);
  }

  private static bool IsFilter(PropertyInfo property)
  {
    return typeof(IFilter).IsAssignableFrom(property.PropertyType);
  }

  private static string FormatValue(object? value)
  {
    if (value == null)
      return string.Empty;

    if (value is DateTime dateTime)
      return dateTime.ToString("o", CultureInfo.InvariantCulture);

    // The API parses the values without the culture (e.g. "1.5", not "1,5").
    return value is IFormattable formattable ? formattable.ToString(null, CultureInfo.InvariantCulture) : value.ToString() ?? string.Empty;
  }
}
