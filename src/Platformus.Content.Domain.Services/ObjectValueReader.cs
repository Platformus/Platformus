// SPDX-FileCopyrightText: Dmitry Sikorsky <dmitry@sikorsky.pro>
// SPDX-License-Identifier: Apache-2.0

using Microsoft.EntityFrameworkCore;
using Platformus.Content.Domain.Models;
using Platformus.Content.Domain.Services.Extensions;
using Platformus.Content.Shared;
using Platformus.Core.Domain.Services.FileStorage;
using Platformus.Core.Shared.Extensions;
using MemberTypes = Platformus.Content.Shared.MemberTypes;
using ObjectEntity = Platformus.Content.Data.Entities.Object;

namespace Platformus.Content.Domain.Services;

// Reads the values of the objects (see ObjectService): the object fields and the member values by the member codes,
// with the localizable values in a culture or in all of them (see ObjectService.AllCultures).
internal static class ObjectValueReader
{
  // Returns the selected fields (with the ID and the included relations), or null if all of them are selected. A
  // ValidationException is thrown if a field refers to an unknown member.
  internal static ObjectFieldSelection? GetFields(Class @class, IReadOnlyCollection<string>? fields, IReadOnlyCollection<RelatedObjectsInclusion>? inclusions)
  {
    if (fields == null)
      return null;

    ObjectFieldSelection fieldSelection = new ObjectFieldSelection(new HashSet<string>(StringComparer.OrdinalIgnoreCase) { ObjectFields.Id }, []);

    foreach (string field in fields)
    {
      if (ObjectFields.Contains(field))
        fieldSelection.ObjectFieldKeys.Add(field);

      else fieldSelection.MemberIds.Add(@class.GetRequiredMember(field).Id);
    }

    // The included relations are replaced by the related objects, so they must be in the values.
    foreach (RelatedObjectsInclusion inclusion in inclusions ?? [])
      fieldSelection.MemberIds.Add(inclusion.Member.Id);

    return fieldSelection;
  }

  // Includes the properties with the files and the localizations: only the ones of the selected members, if they are set.
  internal static IQueryable<ObjectEntity> IncludeProperties(IQueryable<ObjectEntity> objects, ObjectFieldSelection? fields)
  {
    if (fields == null)
    {
      return objects
        .Include(o => o.Properties!).ThenInclude(p => p.FileValue!).ThenInclude(f => f.LocalizedFiles)
        .Include(o => o.Properties!).ThenInclude(p => p.LocalizedProperties);
    }

    // Both paths have the same filter, as EF Core requires.
    List<int> memberIds = fields.MemberIds.ToList();

    return objects
      .Include(o => o.Properties!.Where(p => memberIds.Contains(p.MemberId))).ThenInclude(p => p.FileValue!).ThenInclude(f => f.LocalizedFiles)
      .Include(o => o.Properties!.Where(p => memberIds.Contains(p.MemberId))).ThenInclude(p => p.LocalizedProperties);
  }

  // Creates the values of the object with the selected fields (all of them if they aren't set). The members are named
  // by their codes in camel case, as the object fields (see ObjectFields), but the keys are compared ignoring case, so
  // the values can be read by the codes too (e.g. values["Title"]).
  internal static Dictionary<string, object?> Read(Class @class, ObjectEntity @object, string cultureId, ObjectFieldSelection? fields, FileUrlBuilder fileUrlBuilder)
  {
    Dictionary<string, object?> values = new Dictionary<string, object?>(StringComparer.OrdinalIgnoreCase) { [ObjectFields.Id] = @object.Id, [ObjectFields.ClassCode] = @class.Code };

    if (fields == null || fields.ObjectFieldKeys.Contains(ObjectFields.IsPublished))
      values[ObjectFields.IsPublished] = @object.IsPublished;

    if (fields == null || fields.ObjectFieldKeys.Contains(ObjectFields.Created))
      values[ObjectFields.Created] = DateTimeValues.AsUtc(@object.Created);

    if (fields == null || fields.ObjectFieldKeys.Contains(ObjectFields.Modified))
      values[ObjectFields.Modified] = DateTimeValues.AsUtc(@object.Modified);

    foreach (Member member in @class.Members!.OrderBy(m => m.Position).Where(m => fields == null || fields.MemberIds.Contains(m.Id)))
    {
      values[member.Code!.ToCamelCase()] = MemberTypes.IsRelation(member.MemberTypeId) ? GetRelatedObjectIds(member, @object)
        : member.IsMultiple() ? GetProperties(member, @object).Select(p => GetValue(member, p, cultureId, fileUrlBuilder)).Where(v => v != null).ToList()
        : GetValue(member, GetProperties(member, @object).FirstOrDefault(), cultureId, fileUrlBuilder);
    }

    return values;
  }

  // The related object IDs in their order: a list for the multiple relations, a single ID or null for the others.
  private static object? GetRelatedObjectIds(Member member, ObjectEntity @object)
  {
    List<int> ids = (@object.Properties ?? [])
      .Where(p => p.MemberId == member.Id && p.ObjectValueId != null)
      .OrderBy(p => p.DecimalValue)
      .ThenBy(p => p.Id)
      .Select(p => p.ObjectValueId!.Value)
      .ToList();

    return member.IsMultiple() ? ids : ids.Count == 0 ? null : ids[0];
  }

  // The properties of the member in the order of the values (the members that can have several values keep it in DecimalValue).
  private static IEnumerable<Data.Entities.Property> GetProperties(Member member, ObjectEntity @object)
  {
    return (@object.Properties ?? []).Where(p => p.MemberId == member.Id).OrderBy(p => p.DecimalValue).ThenBy(p => p.Id);
  }

  // Returns the value of the API: the type writes the stored value (see MemberType.Write), and the files are
  // replaced by their values.
  private static object? GetValue(Member member, Data.Entities.Property? property, string cultureId, FileUrlBuilder fileUrlBuilder)
  {
    MemberType? memberType = MemberTypes.Get(member.MemberTypeId);

    if (memberType == null)
      return null;

    if (member.IsLocalizable)
    {
      if (cultureId == ObjectService.AllCultures)
        return property?.LocalizedProperties?.ToDictionary(lp => lp.CultureId, lp => memberType.Write(lp.StringValue));

      return memberType.Write(property?.LocalizedProperties?.FirstOrDefault(lp => lp.CultureId == cultureId)?.StringValue);
    }

    if (memberType.ValueKind == MemberValueKind.File)
      return GetFileValues(property?.FileValue, cultureId, fileUrlBuilder);

    return memberType.Write(GetStoredValue(property, memberType.ValueKind));
  }

  // Returns the value from the column of its kind (see MemberValueKind).
  private static object? GetStoredValue(Data.Entities.Property? property, MemberValueKind valueKind)
  {
    return valueKind switch {
      MemberValueKind.Boolean or MemberValueKind.Integer or MemberValueKind.Decimal => property?.DecimalValue,
      MemberValueKind.Text => property?.StringValue,
      MemberValueKind.DateTime => property?.DateTimeValue,
      MemberValueKind.File => property?.FileValueId,
      MemberValueKind.Relation => property?.ObjectValueId,
      _ => null
    };
  }

  // Returns the values of a file the objects have (or null if there is no file), with the alternative text in the
  // culture.
  private static ObjectFileValues? GetFileValues(Core.Data.Entities.File? file, string cultureId, FileUrlBuilder fileUrlBuilder)
  {
    if (file == null)
      return null;

    return new ObjectFileValues {
      [ObjectFileValues.Id] = file.Id,
      [ObjectFileValues.Name] = file.Name,
      [ObjectFileValues.Url] = fileUrlBuilder.GetUrl(file.Id, file.Name),
      ["contentType"] = file.ContentType,
      ["size"] = file.Size,
      [ObjectFileValues.IsPrivate] = file.IsPrivate,
      ["alt"] = cultureId == ObjectService.AllCultures
        ? file.LocalizedFiles?.ToDictionary(lf => lf.CultureId, lf => lf.Alt)
        : file.LocalizedFiles?.FirstOrDefault(lf => lf.CultureId == cultureId)?.Alt
    };
  }
}
