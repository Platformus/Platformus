// SPDX-FileCopyrightText: Dmitry Sikorsky <dmitry@sikorsky.pro>
// SPDX-License-Identifier: Apache-2.0

using System.Globalization;
using System.Reflection;
using FluentValidation;
using FluentValidation.Results;
using Magicalizer.Filters.Abstractions;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Primitives;
using Platformus.Content.Domain.Models;
using Platformus.Content.Domain.Services.Extensions;
using Platformus.Content.Filters;
using Platformus.Content.Shared;
using Platformus.Core.Shared.Extensions;
using MemberTypes = Platformus.Content.Shared.MemberTypes;

namespace Platformus.Content.Api.Services;

// Parses the filters of the objects from the query string: "<key>.<condition>=<value>", where the key is an
// object field (e.g. "ispublished.equals=false" or "created.from=2026-01-01") or a member code in lowercase (e.g.
// "price.from=10" or "title.contains=abc"), and the condition is a property of the filter that matches its type. The
// keys are compared ignoring case. The lists are repeated, as Magicalizer binds them (e.g. "id.in=3&id.in=7"), so the
// values can contain commas. The dates are parsed as the values of their members are (see DateTimeValues): the dates of
// the date members (e.g. "day.equals=2026-03-20"), and the moments of the other ones and of the creation and the last
// change (a moment without an offset is UTC, e.g. "created.from=2026-01-01").
internal static class ObjectFilterParser
{
  private delegate bool ValueParser<T>(string value, out T result);

  // Parses the filters of the objects of the class, the parameters without a condition (e.g. "sort") are skipped. A
  // ValidationException (named by the parameters) is thrown if a filter is invalid.
  internal static ObjectFilter Parse(Class @class, IQueryCollection query)
  {
    Dictionary<string, IFilter> filters = [];
    ObjectFilter result = new ObjectFilter { Members = filters };
    List<ValidationFailure> failures = [];

    foreach (KeyValuePair<string, StringValues> parameter in query)
    {
      int index = parameter.Key.LastIndexOf('.');

      if (index == -1) continue;

      string name = parameter.Key[..index];
      IFilter? filter;
      DateTimeMemberType dateTimeMemberType = (DateTimeMemberType)MemberTypes.Get(MemberTypes.DateTime)!;

      if (string.Equals(name, ObjectFields.Id, StringComparison.OrdinalIgnoreCase))
        filter = result.Id ??= new IntegerFilter();

      else if (string.Equals(name, ObjectFields.IsPublished, StringComparison.OrdinalIgnoreCase))
        filter = result.IsPublished ??= new BooleanFilter();

      else if (string.Equals(name, ObjectFields.Created, StringComparison.OrdinalIgnoreCase))
        filter = result.Created ??= new DateTimeFilter();

      else if (string.Equals(name, ObjectFields.Modified, StringComparison.OrdinalIgnoreCase))
        filter = result.Modified ??= new DateTimeFilter();

      else
      {
        Member? member = @class.GetMember(name);

        if (member == null)
        {
          failures.Add(new ValidationFailure(parameter.Key, $"There is no member '{name}'."));
          continue;
        }

        if (MemberTypes.IsFile(member.MemberTypeId))
        {
          failures.Add(new ValidationFailure(parameter.Key, $"The objects can't be filtered by '{name}'."));
          continue;
        }

        if (!filters.TryGetValue(member.Code!.ToCamelCase(), out filter))
          filters[member.Code!.ToCamelCase()] = filter = CreateFilter(member);

        if (MemberTypes.Get(member.MemberTypeId) is DateTimeMemberType memberType)
          dateTimeMemberType = memberType;
      }

      PropertyInfo? propertyInfo = filter.GetType().GetProperty(parameter.Key[(index + 1)..], BindingFlags.Public | BindingFlags.Instance | BindingFlags.IgnoreCase);

      if (propertyInfo == null || !TryParse(parameter.Value, propertyInfo.PropertyType, dateTimeMemberType, out object? value))
      {
        failures.Add(new ValidationFailure(parameter.Key, $"The filter '{parameter.Key}' is invalid."));
        continue;
      }

      propertyInfo.SetValue(filter, value);
    }

    if (failures.Count != 0)
      throw new ValidationException(failures);

    return result;
  }

  // Creates the filter that matches the member type (the OpenAPI document describes the filter parameters by it too).
  internal static IFilter CreateFilter(Member member)
  {
    string? memberTypeId = member.MemberTypeId;

    return MemberTypes.GetValueKind(memberTypeId) switch {
      MemberValueKind.Text => new StringFilter(),
      MemberValueKind.Boolean => new BooleanFilter(),
      MemberValueKind.Integer or MemberValueKind.Decimal => new DecimalFilter(),
      MemberValueKind.DateTime => new DateTimeFilter(),

      // The relations are filtered by the IDs of the related objects (e.g. "?category.equals=5" or
      // "?tags.in=3&tags.in=7").
      MemberValueKind.Relation => new IntegerFilter(),
      _ => throw new NotSupportedException($"The member type '{memberTypeId}' isn't supported.")
    };
  }

  // Parses the filter values: each one is an item of a list, and a single value is the first one (as Magicalizer binds
  // them). The numbers are in the invariant format, the dates are parsed by the member type (the moments by default).
  private static bool TryParse(StringValues values, Type type, DateTimeMemberType dateTimeMemberType, out object? result)
  {
    bool TryParseDateTime(string value, out DateTime dateTime) => dateTimeMemberType.TryParseValue(value, out dateTime, isFilter: true);

    result = null;

    if (type == typeof(IEnumerable<string>))
    {
      result = values.Select(v => v ?? string.Empty).ToList();
      return true;
    }

    if (type == typeof(IEnumerable<int>))
      return TryParseList(values, (string v, out int i) => int.TryParse(v, NumberStyles.Integer, CultureInfo.InvariantCulture, out i), out result);

    if (type == typeof(IEnumerable<DateTime>))
      return TryParseList<DateTime>(values, TryParseDateTime, out result);

    if (type == typeof(IEnumerable<decimal>))
      return TryParseList(values, (string v, out decimal d) => decimal.TryParse(v, NumberStyles.Number, CultureInfo.InvariantCulture, out d), out result);

    string value = values.FirstOrDefault() ?? string.Empty;

    if (type == typeof(string))
    {
      result = value;
      return true;
    }

    Type underlyingType = Nullable.GetUnderlyingType(type) ?? type;

    if (underlyingType == typeof(bool) && bool.TryParse(value, out bool boolean))
      result = boolean;

    else if (underlyingType == typeof(int) && int.TryParse(value, NumberStyles.Integer, CultureInfo.InvariantCulture, out int integer))
      result = integer;

    else if (underlyingType == typeof(decimal) && decimal.TryParse(value, NumberStyles.Number, CultureInfo.InvariantCulture, out decimal number))
      result = number;

    else if (underlyingType == typeof(DateTime) && TryParseDateTime(value, out DateTime dateTime))
      result = dateTime;

    return result != null;
  }

  // Parses each value as an item of the list, all of them must be valid.
  private static bool TryParseList<T>(StringValues values, ValueParser<T> parse, out object? result)
  {
    List<T> items = [];
    result = null;

    foreach (string? value in values)
    {
      if (!parse(value ?? string.Empty, out T item))
        return false;

      items.Add(item);
    }

    result = items;
    return true;
  }
}
