// SPDX-FileCopyrightText: Dmitry Sikorsky <dmitry@sikorsky.pro>
// SPDX-License-Identifier: Apache-2.0

using System.Collections;
using System.Globalization;
using System.Reflection;
using System.Text.Json;
using Platformus.Content.Domain.Models;
using Platformus.Content.Domain.Services.Extensions;
using Platformus.Content.Shared;
using MemberTypes = Platformus.Content.Shared.MemberTypes;

namespace Platformus.Content.Domain.Services;

// Maps the objects to the types and back (see ObjectService): the values by the member codes to the matching
// properties of a type, and the properties to the values.
internal static class ObjectMapper
{
  // The fields of the type: the members and the object fields matching its properties, so the values of the other
  // members aren't loaded (e.g. the bodies of the articles for a type with the titles only).
  internal static List<string> GetFields(Class @class, Type type)
  {
    return type.GetProperties(BindingFlags.Public | BindingFlags.Instance)
      .Where(p => p.CanWrite)
      .Select(p => ObjectFields.Contains(p.Name) ? p.Name : @class.GetMember(p.Name)?.Code)
      .Where(field => field != null)
      .Select(field => field!)
      .ToList();
  }

  // Returns the type of the related objects of a property (e.g. Tag for IEnumerable<Tag>), or null if the property
  // holds their IDs.
  internal static Type? GetRelatedObjectType(Type propertyType)
  {
    Type type = GetElementType(propertyType) ?? Nullable.GetUnderlyingType(propertyType) ?? propertyType;

    return type.IsClass && type != typeof(string) ? type : null;
  }

  // Returns the element type of an array or a generic collection (e.g. Tag for IEnumerable<Tag>), or null for the other
  // types.
  private static Type? GetElementType(Type type)
  {
    if (type.IsArray)
      return type.GetElementType();

    return type.IsGenericType && type.GetGenericArguments().Length == 1 && typeof(IEnumerable).IsAssignableFrom(type) ? type.GetGenericArguments()[0] : null;
  }

  // Gets the publication status from the "IsPublished" property of the type, or null if there is no such property.
  internal static bool? GetIsPublished<T>(T @object)
  {
    PropertyInfo? propertyInfo = typeof(T).GetProperty(ObjectFields.IsPublished, BindingFlags.Public | BindingFlags.Instance | BindingFlags.IgnoreCase);

    return propertyInfo?.CanRead == true && propertyInfo.GetValue(@object) is bool isPublished ? isPublished : null;
  }

  internal static Dictionary<string, JsonElement> ToValues<T>(Class @class, T @object)
  {
    Dictionary<string, JsonElement> values = [];

    foreach (PropertyInfo propertyInfo in typeof(T).GetProperties(BindingFlags.Public | BindingFlags.Instance))
    {
      Member? member = propertyInfo.CanRead ? @class.GetMember(propertyInfo.Name) : null;

      if (member == null) continue;

      // A file can't be set by its URL (e.g. a string or a list of strings).
      if (MemberTypes.IsFile(member.MemberTypeId) && (GetElementType(propertyInfo.PropertyType) ?? propertyInfo.PropertyType) == typeof(string))
        continue;

      object? value = propertyInfo.GetValue(@object);

      // The related objects and the files are saved by their IDs.
      if ((MemberTypes.IsRelation(member.MemberTypeId) || MemberTypes.IsFile(member.MemberTypeId)) && GetRelatedObjectType(propertyInfo.PropertyType) is Type relatedType)
        values[member.Code!] = JsonSerializer.SerializeToElement(GetRelatedObjectIds(value, relatedType));

      else values[member.Code!] = ToJsonValue(member, value, propertyInfo.PropertyType);
    }

    return values;
  }

  // Serializes the value of a property. An enum is saved by its name, as the option of a choice member that matches it
  // ignoring case (e.g. Size.Small as "small"), so it's read back the same way.
  private static JsonElement ToJsonValue(Member member, object? value, Type type)
  {
    string[] options = member.MemberTypeId == MemberTypes.Choice
      ? MemberTypeParameters.ParseOptions(JsonParameters.GetString(member.Parameters, MemberTypeParameters.Options))
      : [];

    string GetName(Enum item) => options.FirstOrDefault(o => string.Equals(o, item.ToString(), StringComparison.OrdinalIgnoreCase)) ?? item.ToString();

    return value switch {
      Enum item => JsonSerializer.SerializeToElement(GetName(item)),
      IEnumerable items when value is not string && GetElementType(type)?.IsEnum == true => JsonSerializer.SerializeToElement(items.Cast<object?>().Select(i => i is Enum item ? GetName(item) : null).ToList()),
      _ => JsonSerializer.SerializeToElement(value, type)
    };
  }

  // Returns the IDs of the related objects or files (a single one or a list), taken from their "Id" properties (the
  // objects have the numbers, the files have the codes).
  private static object? GetRelatedObjectIds(object? value, Type relatedType)
  {
    PropertyInfo? idPropertyInfo = relatedType.GetProperty("Id", BindingFlags.Public | BindingFlags.Instance | BindingFlags.IgnoreCase);

    object? GetId(object relatedObject) => idPropertyInfo?.GetValue(relatedObject) switch {
      int id => id,
      string { Length: > 0 } id => id,
      _ => null
    };

    return value switch {
      null => null,
      IEnumerable relatedObjects => relatedObjects.Cast<object>().Select(GetId).Where(id => id != null).ToList(),
      _ => GetId(value)
    };
  }

  internal static T Map<T>(Dictionary<string, object?> values) where T : class, new()
  {
    return (T)Map(typeof(T), values);
  }

  private static object Map(Type type, Dictionary<string, object?> values)
  {
    object result = Activator.CreateInstance(type)!;

    foreach (KeyValuePair<string, object?> value in values)
    {
      PropertyInfo? propertyInfo = type.GetProperty(value.Key, BindingFlags.Public | BindingFlags.Instance | BindingFlags.IgnoreCase);

      if (propertyInfo != null && propertyInfo.CanWrite && value.Value != null && TryConvert(value.Value, propertyInfo.PropertyType, out object? convertedValue))
        propertyInfo.SetValue(result, convertedValue);
    }

    return result;
  }

  // Converts a value to the property type: the values of the related objects to the objects, lists (of the related
  // objects or their IDs) to collections, other values to the type (see ConvertValue). Returns false if the value
  // doesn't match the type (e.g. the IDs of the related objects that weren't included for an object property).
  private static bool TryConvert(object value, Type propertyType, out object? result)
  {
    Type type = Nullable.GetUnderlyingType(propertyType) ?? propertyType;
    Type? elementType = GetElementType(type);

    result = value switch {
      // A file (it has the values too) is converted to its URL for a string property.
      Dictionary<string, object?> file when type == typeof(string) => file.GetValueOrDefault(ObjectFileValues.Url),
      Dictionary<string, object?> values when elementType == null && GetRelatedObjectType(type) != null => Map(type, values),
      // A list of the values (e.g. the related objects or their IDs, the files, or the choices), the items that don't
      // match are skipped.
      IList items when elementType != null => ToCollection(type, elementType, ConvertItems(items, elementType)),
      _ => ConvertValue(value, type)
    };

    return result != null;
  }

  private static IEnumerable<object> ConvertItems(IList items, Type elementType)
  {
    foreach (object? item in items)
      if (item != null && TryConvert(item, elementType, out object? convertedItem))
        yield return convertedItem!;
  }

  // Converts a single value (a text, number, flag, or date of an object) to the type without a loss (see the class), or
  // returns null if it can't be converted.
  private static object? ConvertValue(object value, Type type)
  {
    if (type.IsInstanceOfType(value))
      return value;

    if (type.IsEnum)
      return ConvertToEnum(value, type);

    if (type == typeof(Guid))
      return value is string text && Guid.TryParse(text, out Guid guid) ? guid : null;

    if (type == typeof(DateOnly))
      return value is DateTime date && date.TimeOfDay == TimeSpan.Zero ? DateOnly.FromDateTime(date) : null;

    if (type == typeof(DateTimeOffset))
      return value is DateTime moment && moment.Kind == DateTimeKind.Utc ? new DateTimeOffset(moment) : null;

    return IsNumber(value.GetType()) && IsNumber(type) ? ConvertNumber(Convert.ToDecimal(value, CultureInfo.InvariantCulture), type) : null;
  }

  // Converts a choice (by the name of the enum value, ignoring case) or a number (one of the defined values) to the
  // enum.
  private static object? ConvertToEnum(object value, Type enumType)
  {
    if (value is string name)
    {
      string? enumName = Enum.GetNames(enumType).FirstOrDefault(n => string.Equals(n, name, StringComparison.OrdinalIgnoreCase));

      return enumName == null ? null : Enum.Parse(enumType, enumName);
    }

    if (!IsNumber(value.GetType()))
      return null;

    object? number = ConvertNumber(Convert.ToDecimal(value, CultureInfo.InvariantCulture), Enum.GetUnderlyingType(enumType));

    return number != null && Enum.IsDefined(enumType, number) ? Enum.ToObject(enumType, number) : null;
  }

  // Converts a number to the numeric type: an integer type gets only a whole number within its range (e.g. not 1.5).
  private static object? ConvertNumber(decimal number, Type type)
  {
    if (type == typeof(decimal))
      return number;

    if (type == typeof(double))
      return (double)number;

    if (type == typeof(float))
      return (float)number;

    if (number != decimal.Truncate(number))
      return null;

    try
    {
      return Convert.ChangeType(number, type, CultureInfo.InvariantCulture);
    }

    catch (OverflowException)
    {
      return null;
    }
  }

  // The numeric types (the integers, decimal, double, and float), and not the enums.
  private static bool IsNumber(Type type)
  {
    TypeCode typeCode = Type.GetTypeCode(type);

    return !type.IsEnum && typeCode >= TypeCode.SByte && typeCode <= TypeCode.Decimal;
  }

  // Creates an array or a list (for collection interfaces, e.g. IEnumerable<T> or IReadOnlyList<T>) with the items,
  // or returns null if the collection type isn't supported.
  private static object? ToCollection(Type collectionType, Type elementType, IEnumerable<object> items)
  {
    IList list = (IList)Activator.CreateInstance(typeof(List<>).MakeGenericType(elementType))!;

    foreach (object item in items)
      list.Add(item);

    if (collectionType.IsArray)
    {
      Array array = Array.CreateInstance(elementType, list.Count);

      list.CopyTo(array, 0);
      return array;
    }

    return collectionType.IsInstanceOfType(list) ? list : null;
  }
}
