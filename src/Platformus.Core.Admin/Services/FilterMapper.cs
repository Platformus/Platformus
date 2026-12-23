// SPDX-FileCopyrightText: Dmitry Sikorsky <dmitry@sikorsky.pro>
// SPDX-License-Identifier: Apache-2.0

using System.Collections;
using System.Globalization;
using System.Reflection;
using Magicalizer.Filters.Abstractions;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.WebUtilities;
using Microsoft.Extensions.Primitives;
using Platformus.Core.Admin.Services.Abstractions;

namespace Platformus.Core.Admin.Services;

/// <summary>
/// Creates filters from the query parameters of the current URL.
/// </summary>
public class FilterMapper : IFilterMapper
{
  private readonly NavigationManager navigationManager;

  /// <summary>
  /// Creates the mapper.
  /// </summary>
  public FilterMapper(NavigationManager navigationManager)
  {
    this.navigationManager = navigationManager;
  }

  /// <inheritdoc/>
  public T Map<T>() where T : class, IFilter, new()
  {
    T filter = new T();
    Uri url = new Uri(this.navigationManager.Uri);

    foreach (KeyValuePair<string, StringValues> kvp in QueryHelpers.ParseQuery(url.Query))
      SetFilterPropertyValue(filter, kvp.Key.Split('.'), kvp.Value.ToString());

    return filter;
  }

  // Sets the filter property by its path, creating the nested filters as needed. The values that can't be parsed are ignored.
  private static void SetFilterPropertyValue(IFilter filter, string[] propertyPath, string value)
  {
    if (propertyPath.Length == 0) return;

    string propertyName = propertyPath.First();

    foreach (PropertyInfo property in filter.GetType().GetProperties())
    {
      if (!string.Equals(property.Name, propertyName, StringComparison.OrdinalIgnoreCase)) continue;

      // A collection of the filters (e.g. "any" of EnumerableFilter, as in "localizedProducts.any.name.contains")
      // gets one filter, all the conditions of the query go to it.
      Type? elementFilterType = GetElementFilterType(property);

      if (elementFilterType != null)
      {
        IList? nestedFilters = property.GetValue(filter) as IList;

        if (nestedFilters == null || nestedFilters.Count == 0 || nestedFilters.IsFixedSize)
        {
          nestedFilters = (IList)Activator.CreateInstance(typeof(List<>).MakeGenericType(elementFilterType))!;
          nestedFilters.Add(Activator.CreateInstance(elementFilterType));
          property.SetValue(filter, nestedFilters);
        }

        if (nestedFilters[0] is IFilter elementFilter)
          SetFilterPropertyValue(elementFilter, propertyPath.Skip(1).ToArray(), value);

        return;
      }

      if (IsFilter(property))
      {
        IFilter? nestedFilter = property.GetValue(filter) as IFilter ?? Activator.CreateInstance(property.PropertyType) as IFilter;

        if (nestedFilter != null)
        {
          property.SetValue(filter, nestedFilter);
          SetFilterPropertyValue(nestedFilter, propertyPath.Skip(1).ToArray(), value);
        }

        return;
      }

      Type type = Nullable.GetUnderlyingType(property.PropertyType) ?? property.PropertyType;

      if (type == typeof(bool))
      {
        if (bool.TryParse(value, out bool result))
          property.SetValue(filter, result);
      }

      else if (type == typeof(byte))
      {
        if (byte.TryParse(value, CultureInfo.InvariantCulture, out byte result))
          property.SetValue(filter, result);
      }

      else if (type == typeof(short))
      {
        if (short.TryParse(value, CultureInfo.InvariantCulture, out short result))
          property.SetValue(filter, result);
      }

      else if (type == typeof(int))
      {
        if (int.TryParse(value, CultureInfo.InvariantCulture, out int result))
          property.SetValue(filter, result);
      }

      else if (type == typeof(long))
      {
        if (long.TryParse(value, CultureInfo.InvariantCulture, out long result))
          property.SetValue(filter, result);
      }

      else if (type == typeof(float))
      {
        if (float.TryParse(value, CultureInfo.InvariantCulture, out float result))
          property.SetValue(filter, result);
      }

      else if (type == typeof(double))
      {
        if (double.TryParse(value, CultureInfo.InvariantCulture, out double result))
          property.SetValue(filter, result);
      }

      else if (type == typeof(decimal))
      {
        if (decimal.TryParse(value, CultureInfo.InvariantCulture, out decimal result))
          property.SetValue(filter, result);
      }

      else if (type == typeof(Guid))
      {
        if (Guid.TryParse(value, out Guid result))
          property.SetValue(filter, result);
      }

      // The date range filters set the local days (e.g. "created.to=2026-10-21"), and the times are compared in UTC, so
      // a day becomes the UTC time of its start ("from") or end ("to"), as the whole day is included.
      else if (type == typeof(DateTime))
      {
        if (DateOnly.TryParseExact(value, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out DateOnly date))
          property.SetValue(filter, property.Name == nameof(DateTimeFilter.To) ? ToUniversalTime(date.AddDays(1)).AddTicks(-1) : ToUniversalTime(date));

        else if (DateTime.TryParse(value, CultureInfo.InvariantCulture, out DateTime result))
          property.SetValue(filter, result);
      }

      else if (type == typeof(string))
        property.SetValue(filter, value);
    }
  }

  // The start of the local day in UTC.
  private static DateTime ToUniversalTime(DateOnly date)
  {
    return DateTime.SpecifyKind(date.ToDateTime(TimeOnly.MinValue), DateTimeKind.Local).ToUniversalTime();
  }

  private static bool IsFilter(PropertyInfo property)
  {
    return typeof(IFilter).IsAssignableFrom(property.PropertyType);
  }

  // The type of the filters of a collection property (e.g. IEnumerable<LocalizedProductFilter>), or null if it isn't one.
  private static Type? GetElementFilterType(PropertyInfo property)
  {
    Type type = property.PropertyType;

    if (!type.IsGenericType || type.GetGenericTypeDefinition() != typeof(IEnumerable<>)) return null;

    Type elementType = type.GetGenericArguments()[0];

    return typeof(IFilter).IsAssignableFrom(elementType) ? elementType : null;
  }
}
