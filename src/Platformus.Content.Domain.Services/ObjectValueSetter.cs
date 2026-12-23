// SPDX-FileCopyrightText: Dmitry Sikorsky <dmitry@sikorsky.pro>
// SPDX-License-Identifier: Apache-2.0

using System.Text.Json;
using FluentValidation;
using FluentValidation.Results;
using Platformus.Content.Domain.Models;
using Platformus.Content.Domain.Services.Extensions;
using Platformus.Content.Shared;
using Platformus.Core.Domain.Models;
using MemberTypes = Platformus.Content.Shared.MemberTypes;

namespace Platformus.Content.Domain.Services;

// Sets the values of the objects (see ObjectService) to their properties: a localizable value is either
// a string (for the given culture) or an object with the values by culture (e.g. {"en": "...", "uk": "..."}). The HTML
// values are sanitized (see HtmlValueSanitizer).
internal static class ObjectValueSetter
{
  // Sets the values by the member codes to the properties of the object, keeping the members that aren't in the
  // values. The object fields (see ObjectFields) are skipped. A ValidationException (named by the codes) is thrown if a
  // code or value is invalid.
  internal static void Set(Class @class, Models.Object @object, IReadOnlyDictionary<string, JsonElement> values, string cultureId, IReadOnlyCollection<string> cultureIds, HtmlValueSanitizer htmlValueSanitizer)
  {
    List<Property> properties = @object.Properties?.ToList() ?? [];
    List<ValidationFailure> failures = [];

    foreach (KeyValuePair<string, JsonElement> value in values)
    {
      // The object fields aren't members (the publication status is set separately, the other ones by the server).
      if (ObjectFields.Contains(value.Key)) continue;

      Member? member = @class.GetMember(value.Key);

      if (member == null)
      {
        failures.Add(new ValidationFailure(value.Key, $"There is no member '{value.Key}'."));
        continue;
      }

      MemberType? memberType = MemberTypes.Get(member.MemberTypeId);

      // A member that can have several values has a property per value.
      bool isSet = memberType?.CanBeMultiple == true
        ? TrySetValues(member, memberType, properties, value.Value)
        : memberType != null && TrySetValue(member, memberType, properties, value.Value, cultureId, cultureIds, htmlValueSanitizer);

      if (!isSet)
        failures.Add(new ValidationFailure(value.Key, $"The value of '{value.Key}' is invalid."));
    }

    if (failures.Count != 0)
      throw new ValidationException(failures);

    @object.Properties = properties;
  }

  // Replaces the values of a member that can have several ones (e.g. a choice, file, or relation member): a value, an
  // array of them if the member is multiple, or null. The existing properties are reused, so their IDs stay the same,
  // the extra ones are removed and then deleted by the object service. The order is kept in DecimalValue.
  private static bool TrySetValues(Member member, MemberType memberType, List<Property> properties, JsonElement value)
  {
    // A single value can't be an array.
    if (value.ValueKind == JsonValueKind.Array && !member.IsMultiple())
      return false;

    List<JsonElement> items = value.ValueKind switch {
      JsonValueKind.Null => [],
      JsonValueKind.Array => value.EnumerateArray().ToList(),
      _ => [value]
    };

    List<object> values = [];

    foreach (JsonElement item in items)
    {
      // Each value must be set (e.g. a choice can't be empty).
      if (!memberType.TryRead(item, out object? itemValue) || itemValue is null or "")
        return false;

      values.Add(itemValue);
    }

    List<Property> existingProperties = properties.Where(p => p.Member?.Id == member.Id).OrderBy(p => p.DecimalValue).ThenBy(p => p.Id).ToList();

    properties.RemoveAll(p => p.Member?.Id == member.Id);

    for (int i = 0; i < values.Count; i++)
    {
      Property property = i < existingProperties.Count ? existingProperties[i] : new Property { Member = new Models.Member { Id = member.Id } };

      SetValue(property, memberType.ValueKind, values[i]);
      property.DecimalValue = i + 1;
      properties.Add(property);
    }

    return true;
  }

  // Sets the value of a member that has only one (a localizable one is set by culture, see the class).
  private static bool TrySetValue(Member member, MemberType memberType, List<Property> properties, JsonElement value, string cultureId, IReadOnlyCollection<string> cultureIds, HtmlValueSanitizer htmlValueSanitizer)
  {
    Property? property = properties.FirstOrDefault(p => p.Member?.Id == member.Id);

    if (property == null)
    {
      property = new Property { Member = new Models.Member { Id = member.Id } };
      properties.Add(property);
    }

    if (member.IsLocalizable)
    {
      IEnumerable<(string CultureId, JsonElement Value)> localizations = value.ValueKind == JsonValueKind.Object
        ? value.EnumerateObject().Select(l => (l.Name, l.Value))
        : [(cultureId, value)];

      foreach ((string localizationCultureId, JsonElement localization) in localizations)
      {
        if (!cultureIds.Contains(localizationCultureId) || !TryRead(memberType, localization, htmlValueSanitizer, out object? localizedValue))
          return false;

        GetLocalizedProperty(property, localizationCultureId).StringValue = (string?)localizedValue;
      }

      return true;
    }

    if (!TryRead(memberType, value, htmlValueSanitizer, out object? storedValue))
      return false;

    SetValue(property, memberType.ValueKind, storedValue);
    return true;
  }

  // Reads the value of a member with only one value, sanitizing the HTML.
  private static bool TryRead(MemberType memberType, JsonElement json, HtmlValueSanitizer htmlValueSanitizer, out object? value)
  {
    if (!memberType.TryRead(json, out value))
      return false;

    if (memberType is HtmlMemberType && value is string html)
      value = htmlValueSanitizer.Sanitize(html);

    return true;
  }

  // Sets the value to the column of its kind (see MemberValueKind) and clears the other ones.
  private static void SetValue(Property property, MemberValueKind valueKind, object? value)
  {
    property.DecimalValue = valueKind is MemberValueKind.Boolean or MemberValueKind.Integer or MemberValueKind.Decimal ? (decimal?)value : null;
    property.StringValue = valueKind == MemberValueKind.Text ? (string?)value : null;
    property.DateTimeValue = valueKind == MemberValueKind.DateTime ? (DateTime?)value : null;
    property.FileValueId = valueKind == MemberValueKind.File ? (string?)value : null;
    property.ObjectValueId = valueKind == MemberValueKind.Relation ? (int?)value : null;
  }

  // Returns the localization of the property for the culture, adding it if it's missing.
  private static LocalizedProperty GetLocalizedProperty(Property property, string cultureId)
  {
    List<LocalizedProperty> localizedProperties = property.LocalizedProperties?.ToList() ?? [];
    LocalizedProperty? localizedProperty = localizedProperties.FirstOrDefault(lp => lp.Culture?.Id == cultureId);

    if (localizedProperty == null)
    {
      localizedProperty = new LocalizedProperty { Culture = new Culture { Id = cultureId } };
      localizedProperties.Add(localizedProperty);
      property.LocalizedProperties = localizedProperties;
    }

    return localizedProperty;
  }
}
