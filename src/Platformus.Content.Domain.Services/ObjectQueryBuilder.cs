// SPDX-FileCopyrightText: Dmitry Sikorsky <dmitry@sikorsky.pro>
// SPDX-License-Identifier: Apache-2.0

using System.Linq.Expressions;
using System.Reflection;
using FluentValidation;
using FluentValidation.Results;
using Magicalizer.Filters.Abstractions;
using Platformus.Content.Domain.Models;
using Platformus.Content.Domain.Services.Extensions;
using Platformus.Content.Filters;
using Platformus.Content.Shared;
using MemberTypes = Platformus.Content.Shared.MemberTypes;
using ObjectEntity = Platformus.Content.Data.Entities.Object;

namespace Platformus.Content.Domain.Services;

// Builds the database queries of the objects: filters the objects by the object fields and the members, and sorts them
// (see ObjectService). The values are compared in a single culture.
internal static class ObjectQueryBuilder
{
  // The methods the database translates (e.g. into LIKE and IN) are taken from the delegates, so the compiler picks the
  // overloads.
  private static readonly MethodInfo StringContains = new Func<string, bool>(string.Empty.Contains).Method;
  private static readonly MethodInfo StringStartsWith = new Func<string, bool>(string.Empty.StartsWith).Method;
  private static readonly MethodInfo StringEndsWith = new Func<string, bool>(string.Empty.EndsWith).Method;
  private static readonly MethodInfo StringToLower = new Func<string>(string.Empty.ToLower).Method;
  private static readonly MethodInfo EnumerableContains = new Func<IEnumerable<object>, object, bool>(Enumerable.Contains).Method.GetGenericMethodDefinition();

  // Filters the objects (already of the class) by the object fields and the member codes, the class of the filter is
  // ignored. A ValidationException is thrown if a filter refers to an unknown member or doesn't match its type.
  internal static IQueryable<ObjectEntity> Filter(IQueryable<ObjectEntity> objects, Class @class, ObjectFilter? filter, string cultureId)
  {
    if (filter?.IsPublished != null)
      objects = objects.Where(Combine<bool>(o => o.IsPublished, value => GetConditions(value, filter.IsPublished)));

    if (filter?.Id != null)
      objects = objects.Where(Combine<int>(o => o.Id, value => GetConditions(value, filter.Id)));

    if (filter?.Url != null)
      objects = objects.Where(o => o.Properties!.Any(p => p.Member!.MemberTypeId == MemberTypes.Url && p.StringValue == filter.Url));

    if (filter?.Created != null)
      objects = objects.Where(Combine<DateTime?>(o => o.Created, value => GetConditions(value, ToUniversalTime(filter.Created))));

    if (filter?.Modified != null)
      objects = objects.Where(Combine<DateTime?>(o => o.Modified, value => GetConditions(value, ToUniversalTime(filter.Modified))));

    if (filter?.Members != null)
    {
      foreach (KeyValuePair<string, IFilter> memberFilter in filter.Members)
      {
        Member member = @class.GetRequiredMember(memberFilter.Key);

        objects = MemberTypes.IsRelation(member.MemberTypeId) ? ApplyRelationFilter(objects, member, memberFilter.Key, memberFilter.Value)
          : member.IsMultiple() ? ApplyMultipleChoiceFilter(objects, member, memberFilter.Key, memberFilter.Value)
          : objects.Where(GetPredicate(member, memberFilter.Key, memberFilter.Value, cultureId));
      }
    }

    return objects;
  }

  // Sorts the objects by the comma-separated member codes (or "id", "created", "modified"), prefixed with "-" for
  // descending order, and then by ID. A ValidationException is thrown if a code refers to an unknown member or to one
  // that can't be sorted by.
  internal static IQueryable<ObjectEntity> Sort(IQueryable<ObjectEntity> objects, Class @class, string? sort, string cultureId)
  {
    IOrderedQueryable<ObjectEntity>? result = null;

    foreach (string part in (sort ?? string.Empty).Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
    {
      bool isDescending = part[0] == '-';
      string code = isDescending ? part[1..].Trim() : part;

      if (string.Equals(code, ObjectFields.Id, StringComparison.OrdinalIgnoreCase))
      {
        result = OrderBy(objects, result, o => o.Id, isDescending);
        continue;
      }

      if (string.Equals(code, ObjectFields.Created, StringComparison.OrdinalIgnoreCase))
      {
        result = OrderBy(objects, result, o => o.Created, isDescending);
        continue;
      }

      if (string.Equals(code, ObjectFields.Modified, StringComparison.OrdinalIgnoreCase))
      {
        result = OrderBy(objects, result, o => o.Modified, isDescending);
        continue;
      }

      Member member = @class.GetRequiredMember(code);

      // A member with several values has no single value to sort by.
      if (member.IsMultiple())
        throw new ValidationException([new ValidationFailure(part, $"The objects can't be sorted by '{code}'.")]);

      if (MemberTypes.IsString(member.MemberTypeId))
        result = OrderBy(objects, result, GetStringValue(member, cultureId), isDescending);

      else if (MemberTypes.IsDecimal(member.MemberTypeId))
        result = OrderBy(objects, result, GetDecimalValue(member), isDescending);

      else if (MemberTypes.IsDateTime(member.MemberTypeId))
        result = OrderBy(objects, result, GetDateTimeValue(member), isDescending);

      // The relations can't be sorted by.
      else throw new ValidationException([new ValidationFailure(part, $"The objects can't be sorted by '{code}'.")]);
    }

    // Ordering by ID last keeps the paging stable.
    return result == null ? objects.OrderBy(o => o.Id) : result.ThenBy(o => o.Id);
  }

  private static Expression<Func<ObjectEntity, bool>> Combine<TValue>(Expression<Func<ObjectEntity, TValue>> value, Func<Expression, IEnumerable<Expression>> getConditions)
  {
    Expression body = getConditions(value.Body).Aggregate((Expression)Expression.Constant(true), Expression.AndAlso);

    return Expression.Lambda<Func<ObjectEntity, bool>>(body, value.Parameters);
  }

  private static IEnumerable<Expression> GetConditions(Expression value, StringFilter filter)
  {
    if (filter.IsNull != null)
      yield return GetNullCondition(value, filter.IsNull.Value);

    if (filter.Equals != null)
      yield return Expression.Equal(value, Parameter<string?>(filter.Equals));

    if (filter.NotEquals != null)
      yield return Expression.NotEqual(value, Parameter<string?>(filter.NotEquals));

    // "contains", "startsWith", and "endsWith" ignore the case, as the editors and the visitors search without thinking
    // of it (the databases compare text differently, so both sides are lowered; SQLite lowers only the ASCII letters
    // unless the app replaces its lower() function with a Unicode one).
    if (filter.Contains != null)
      yield return Expression.Call(Expression.Call(value, StringToLower), StringContains, Parameter<string?>(filter.Contains.ToLowerInvariant()));

    if (filter.StartsWith != null)
      yield return Expression.Call(Expression.Call(value, StringToLower), StringStartsWith, Parameter<string?>(filter.StartsWith.ToLowerInvariant()));

    if (filter.EndsWith != null)
      yield return Expression.Call(Expression.Call(value, StringToLower), StringEndsWith, Parameter<string?>(filter.EndsWith.ToLowerInvariant()));

    if (filter.In != null)
      yield return GetInCondition(value, filter.In.Select(v => (string?)v), isNotIn: false);

    if (filter.NotIn != null)
      yield return GetInCondition(value, filter.NotIn.Select(v => (string?)v), isNotIn: true);
  }

  // The conditions of the publication status.
  private static IEnumerable<Expression> GetConditions(Expression value, BooleanFilter filter)
  {
    if (filter.IsNull != null)
      yield return GetNullCondition(value, filter.IsNull.Value);

    if (filter.Equals != null)
      yield return Expression.Equal(value, Parameter(filter.Equals.Value));
  }

  private static IEnumerable<Expression> GetConditions(Expression value, IntegerFilter filter)
  {
    if (filter.IsNull != null)
      yield return GetNullCondition(value, filter.IsNull.Value);

    if (filter.Equals != null)
      yield return Expression.Equal(value, Parameter((int)filter.Equals));

    if (filter.NotEquals != null)
      yield return Expression.NotEqual(value, Parameter((int)filter.NotEquals));

    if (filter.From != null)
      yield return Expression.GreaterThanOrEqual(value, Parameter((int)filter.From));

    if (filter.To != null)
      yield return Expression.LessThanOrEqual(value, Parameter((int)filter.To));

    if (filter.In != null)
      yield return GetInCondition(value, filter.In, isNotIn: false);

    if (filter.NotIn != null)
      yield return GetInCondition(value, filter.NotIn, isNotIn: true);
  }

  private static IEnumerable<Expression> GetConditions(Expression value, DecimalFilter filter)
  {
    if (filter.IsNull != null)
      yield return GetNullCondition(value, filter.IsNull.Value);

    if (filter.Equals != null)
      yield return Expression.Equal(value, Parameter(filter.Equals));

    if (filter.NotEquals != null)
      yield return Expression.NotEqual(value, Parameter(filter.NotEquals));

    if (filter.From != null)
      yield return Expression.GreaterThanOrEqual(value, Parameter(filter.From));

    if (filter.To != null)
      yield return Expression.LessThanOrEqual(value, Parameter(filter.To));

    if (filter.In != null)
      yield return GetInCondition(value, filter.In.Select(v => (decimal?)v), isNotIn: false);

    if (filter.NotIn != null)
      yield return GetInCondition(value, filter.NotIn.Select(v => (decimal?)v), isNotIn: true);
  }

  private static IEnumerable<Expression> GetConditions(Expression value, DateTimeFilter filter)
  {
    if (filter.IsNull != null)
      yield return GetNullCondition(value, filter.IsNull.Value);

    if (filter.Equals != null)
      yield return Expression.Equal(value, Parameter(filter.Equals));

    if (filter.NotEquals != null)
      yield return Expression.NotEqual(value, Parameter(filter.NotEquals));

    if (filter.From != null)
      yield return Expression.GreaterThanOrEqual(value, Parameter(filter.From));

    if (filter.To != null)
      yield return Expression.LessThanOrEqual(value, Parameter(filter.To));

    if (filter.In != null)
      yield return GetInCondition(value, filter.In.Select(v => (DateTime?)v), isNotIn: false);

    if (filter.NotIn != null)
      yield return GetInCondition(value, filter.NotIn.Select(v => (DateTime?)v), isNotIn: true);
  }

  // The conditions of a flag member (it's stored as a number).
  private static IEnumerable<Expression> GetFlagConditions(Expression value, BooleanFilter filter)
  {
    if (filter.IsNull != null)
      yield return GetNullCondition(value, filter.IsNull.Value);

    if (filter.Equals == true)
      yield return Expression.Equal(value, Parameter<decimal?>(1));

    // The unset flags are false too.
    else if (filter.Equals == false)
      yield return Expression.OrElse(Expression.Equal(value, Parameter<decimal?>(null)), Expression.NotEqual(value, Parameter<decimal?>(1)));
  }

  // Checks whether the value is null (or, if not, isn't). A value of a non-nullable type is never null.
  private static Expression GetNullCondition(Expression value, bool isNull)
  {
    if (value.Type.IsValueType && Nullable.GetUnderlyingType(value.Type) == null)
      return Expression.Constant(!isNull);

    Expression nullValue = Expression.Constant(null, value.Type);

    return isNull ? Expression.Equal(value, nullValue) : Expression.NotEqual(value, nullValue);
  }

  // Checks whether the value is in the list (or, if not, isn't). The values must be of the value type.
  private static Expression GetInCondition<T>(Expression value, IEnumerable<T> values, bool isNotIn)
  {
    Expression condition = Expression.Call(EnumerableContains.MakeGenericMethod(typeof(T)), Parameter(values.ToList()), value);

    return isNotIn ? Expression.Not(condition) : condition;
  }

  // Wraps the value into an object member, so EF Core passes it as an SQL parameter instead of embedding it into the SQL.
  private static Expression Parameter<T>(T value)
  {
    return Expression.Property(Expression.Constant(new ValueHolder<T>(value)), nameof(ValueHolder<T>.Value));
  }

  // The times are stored in UTC, so the ones with a time zone are converted, and the ones without it are UTC already.
  private static DateTimeFilter ToUniversalTime(DateTimeFilter filter)
  {
    static DateTime? Convert(DateTime? value) => value?.Kind == DateTimeKind.Local ? value.Value.ToUniversalTime() : value;

    return new DateTimeFilter(
      filter.IsNull,
      Convert(filter.Equals),
      Convert(filter.NotEquals),
      Convert(filter.From),
      Convert(filter.To),
      filter.In?.Select(v => Convert(v)!.Value).ToList(),
      filter.NotIn?.Select(v => Convert(v)!.Value).ToList()
    );
  }

  // Filters the objects by the related ones: "equals" and "in" match the objects related to any of the given ones (e.g.
  // the products with the tag), "notEquals" the ones that aren't related to it, "isNull" and "isNotNull" the ones
  // without or with the relations.
  private static IQueryable<ObjectEntity> ApplyRelationFilter(IQueryable<ObjectEntity> objects, Member member, string key, IFilter filter)
  {
    if (filter is not IntegerFilter integerFilter)
      throw new ValidationException([new ValidationFailure(key, $"The filter of '{key}' doesn't match its type.")]);

    // The related objects have no order.
    List<ValidationFailure> failures = [];

    if (integerFilter.From != null)
      failures.Add(new ValidationFailure($"{key}.from", $"The objects can't be filtered by '{key}' as by a number."));

    if (integerFilter.To != null)
      failures.Add(new ValidationFailure($"{key}.to", $"The objects can't be filtered by '{key}' as by a number."));

    if (failures.Count != 0)
      throw new ValidationException(failures);

    int memberId = member.Id;

    if (integerFilter.Equals != null)
    {
      int id = integerFilter.Equals.Value;

      objects = objects.Where(o => o.Properties!.Any(p => p.MemberId == memberId && p.ObjectValueId == id));
    }

    if (integerFilter.NotEquals != null)
    {
      int id = integerFilter.NotEquals.Value;

      objects = objects.Where(o => !o.Properties!.Any(p => p.MemberId == memberId && p.ObjectValueId == id));
    }

    if (integerFilter.In != null)
    {
      List<int?> ids = integerFilter.In.Select(id => (int?)id).ToList();

      objects = objects.Where(o => o.Properties!.Any(p => p.MemberId == memberId && ids.Contains(p.ObjectValueId)));
    }

    if (integerFilter.NotIn != null)
    {
      List<int?> ids = integerFilter.NotIn.Select(id => (int?)id).ToList();

      objects = objects.Where(o => !o.Properties!.Any(p => p.MemberId == memberId && ids.Contains(p.ObjectValueId)));
    }

    if (integerFilter.IsNull == true)
      objects = objects.Where(o => !o.Properties!.Any(p => p.MemberId == memberId && p.ObjectValueId != null));

    else if (integerFilter.IsNull == false)
      objects = objects.Where(o => o.Properties!.Any(p => p.MemberId == memberId && p.ObjectValueId != null));

    return objects;
  }

  // Filters the objects by the values of a multiple choice member: "equals", "contains", "startsWith", "endsWith", and
  // "in" match the objects with any of the values matching, "notEquals" and "notIn" the ones without the values,
  // "isNull" the ones without (or, if false, with) the values. "contains", "startsWith", and "endsWith" ignore the
  // case, as for the single values (see the conditions of the string filter).
  private static IQueryable<ObjectEntity> ApplyMultipleChoiceFilter(IQueryable<ObjectEntity> objects, Member member, string key, IFilter filter)
  {
    if (member.MemberTypeId != MemberTypes.Choice || filter is not StringFilter stringFilter)
      throw new ValidationException([new ValidationFailure(key, $"The filter of '{key}' doesn't match its type.")]);

    int memberId = member.Id;

    if (stringFilter.Equals != null)
    {
      string value = stringFilter.Equals;

      objects = objects.Where(o => o.Properties!.Any(p => p.MemberId == memberId && p.StringValue == value));
    }

    if (stringFilter.NotEquals != null)
    {
      string value = stringFilter.NotEquals;

      objects = objects.Where(o => !o.Properties!.Any(p => p.MemberId == memberId && p.StringValue == value));
    }

    if (stringFilter.Contains != null)
    {
      string value = stringFilter.Contains.ToLowerInvariant();

      objects = objects.Where(o => o.Properties!.Any(p => p.MemberId == memberId && p.StringValue!.ToLower().Contains(value)));
    }

    if (stringFilter.StartsWith != null)
    {
      string value = stringFilter.StartsWith.ToLowerInvariant();

      objects = objects.Where(o => o.Properties!.Any(p => p.MemberId == memberId && p.StringValue!.ToLower().StartsWith(value)));
    }

    if (stringFilter.EndsWith != null)
    {
      string value = stringFilter.EndsWith.ToLowerInvariant();

      objects = objects.Where(o => o.Properties!.Any(p => p.MemberId == memberId && p.StringValue!.ToLower().EndsWith(value)));
    }

    if (stringFilter.In != null)
    {
      List<string?> values = stringFilter.In.Select(v => (string?)v).ToList();

      objects = objects.Where(o => o.Properties!.Any(p => p.MemberId == memberId && values.Contains(p.StringValue)));
    }

    if (stringFilter.NotIn != null)
    {
      List<string?> values = stringFilter.NotIn.Select(v => (string?)v).ToList();

      objects = objects.Where(o => !o.Properties!.Any(p => p.MemberId == memberId && values.Contains(p.StringValue)));
    }

    if (stringFilter.IsNull == true)
      objects = objects.Where(o => !o.Properties!.Any(p => p.MemberId == memberId && p.StringValue != null));

    else if (stringFilter.IsNull == false)
      objects = objects.Where(o => o.Properties!.Any(p => p.MemberId == memberId && p.StringValue != null));

    return objects;
  }

  private static Expression<Func<ObjectEntity, bool>> GetPredicate(Member member, string key, IFilter filter, string cultureId)
  {
    MemberValueKind? valueKind = MemberTypes.GetValueKind(member.MemberTypeId);

    if (valueKind == MemberValueKind.Text && filter is StringFilter stringFilter)
      return Combine(GetStringValue(member, cultureId), value => GetConditions(value, stringFilter));

    if (valueKind == MemberValueKind.Boolean && filter is BooleanFilter booleanFilter)
      return Combine(GetDecimalValue(member), value => GetFlagConditions(value, booleanFilter));

    // A flag can be filtered by its stored number (0 or 1) too.
    if (valueKind is MemberValueKind.Boolean or MemberValueKind.Integer or MemberValueKind.Decimal && filter is DecimalFilter decimalFilter)
      return Combine(GetDecimalValue(member), value => GetConditions(value, decimalFilter));

    if (valueKind == MemberValueKind.DateTime && filter is DateTimeFilter dateTimeFilter)
      return Combine(GetDateTimeValue(member), value => GetConditions(value, dateTimeFilter));

    throw new ValidationException([new ValidationFailure(key, $"The filter of '{key}' doesn't match its type.")]);
  }

  private static Expression<Func<ObjectEntity, string?>> GetStringValue(Member member, string cultureId)
  {
    int memberId = member.Id;

    if (member.IsLocalizable)
      return o => o.Properties!.Where(p => p.MemberId == memberId).SelectMany(p => p.LocalizedProperties!).Where(lp => lp.CultureId == cultureId).Select(lp => lp.StringValue).FirstOrDefault();

    return o => o.Properties!.Where(p => p.MemberId == memberId).Select(p => p.StringValue).FirstOrDefault();
  }

  private static Expression<Func<ObjectEntity, decimal?>> GetDecimalValue(Member member)
  {
    int memberId = member.Id;

    return o => o.Properties!.Where(p => p.MemberId == memberId).Select(p => p.DecimalValue).FirstOrDefault();
  }

  private static Expression<Func<ObjectEntity, DateTime?>> GetDateTimeValue(Member member)
  {
    int memberId = member.Id;

    return o => o.Properties!.Where(p => p.MemberId == memberId).Select(p => p.DateTimeValue).FirstOrDefault();
  }

  private static IOrderedQueryable<ObjectEntity> OrderBy<TKey>(IQueryable<ObjectEntity> objects, IOrderedQueryable<ObjectEntity>? ordered, Expression<Func<ObjectEntity, TKey>> key, bool isDescending)
  {
    if (ordered == null)
      return isDescending ? objects.OrderByDescending(key) : objects.OrderBy(key);

    return isDescending ? ordered.ThenByDescending(key) : ordered.ThenBy(key);
  }

  private sealed class ValueHolder<T>
  {
    public T Value { get; }

    public ValueHolder(T value)
    {
      this.Value = value;
    }
  }
}
