// SPDX-FileCopyrightText: Dmitry Sikorsky <dmitry@sikorsky.pro>
// SPDX-License-Identifier: Apache-2.0

using System.Globalization;
using System.Reflection;
using System.Text.Json;
using FluentValidation;
using FluentValidation.Results;
using Magicalizer.Domain;
using Magicalizer.Domain.Services.Abstractions;
using Magicalizer.Filters.Abstractions;
using Microsoft.EntityFrameworkCore;
using Platformus.Content.Domain.Models;
using Platformus.Content.Domain.Services.Extensions;
using Platformus.Content.Filters;
using Platformus.Content.Shared;
using Platformus.Core.Domain.Services.Abstractions;
using Platformus.Core.Domain.Services.Abstractions.Events;
using Platformus.Core.Domain.Services.FileStorage;
using Platformus.Core.Shared.Extensions;
using MemberTypes = Platformus.Content.Shared.MemberTypes;
using ObjectEntity = Platformus.Content.Data.Entities.Object;

namespace Platformus.Content.Domain.Services;

/// <summary>
/// Works with the objects of the classes, filtering, sorting, and paging them in the database. An object is got and
/// saved either as an instance of a type (e.g. <c>GetAllAsync&lt;Post&gt;(filter)</c>, see below), or as its values
/// (e.g. <c>GetAllAsync(@class)</c>, the way the API returns them): the object fields (see <see cref="ObjectFields"/>)
/// and the member values by the member codes in camel case (e.g. "publicationDate"). The codes are compared ignoring
/// case everywhere (in the values, filters, sort, and fields). The localizable values are in a culture, or in all of
/// them (see <see cref="AllCultures"/>). Drafts are returned too, unless they are filtered out by
/// <see cref="ObjectFilter.IsPublished"/>. The HTML values are saved sanitized (see <see cref="HtmlValueSanitizer"/>),
/// so they are safe to show.
/// <para>
/// The properties of a type match the member codes ignoring case, the others are ignored ("Id" gets the object ID,
/// "IsPublished" gets and sets the publication status, "Created" and "Modified" get the creation and last change times
/// in UTC).
/// A relation property gets the related object IDs if it's an <c>int</c> or a collection of them (e.g.
/// <c>int[]</c>), or the related objects themselves if it's another type or a collection of it (e.g.
/// <c>Category</c> or <c>IEnumerable&lt;Tag&gt;</c>).
/// The related objects are loaded the same way, with their own related objects, except for the types that are already
/// being loaded (e.g. the parent category of a category gets null), to avoid endless nesting. When an object is saved,
/// the related objects are saved by their IDs (the "Id" properties). An image or file property gets the URL of the file
/// if it's a <c>string</c>, or the file itself if it's another type (with the "Id", "Name", "Url", "ContentType",
/// "Size", and "Alt" properties). The files are saved by their IDs too (the "Id" properties, the URLs aren't saved). A
/// member with several values (e.g. a multiple choice or images) is a
/// collection of them (e.g. <c>string[]</c> or <c>IEnumerable&lt;Image&gt;</c>).
/// A value is set to a property of another type if it converts without a loss: a choice to an enum by name (ignoring
/// case, an enum is saved as the matching option), a whole number to an integer type within its range, a date without
/// the time to <c>DateOnly</c>, a moment (UTC) to <c>DateTimeOffset</c>, and a text to <c>Guid</c>. The other values
/// are skipped, so the property keeps its default value (e.g. 1.5 for an <c>int</c>).
/// The moments (see <see cref="DateTimeValues"/>) are read in UTC, and saved from a <c>DateTime</c> in UTC (e.g.
/// <c>DateTime.UtcNow</c>) or a <c>DateTimeOffset</c>; a <c>DateTime</c> without a time zone is invalid for them.
/// </para>
/// </summary>
public class ObjectService
{
  /// <summary>
  /// Culture that returns the localizable values in all the cultures, as the objects with the values by culture (e.g.
  /// {"en": "...", "uk": "..."}, the same format the values are set in), and the alternative texts of the files the
  /// same way.
  /// The values are filtered and sorted in the current culture then. The values can't be set in it, as it's no single
  /// culture.
  /// </summary>
  public const string AllCultures = "*";

  private readonly DbContext dbContext;
  private readonly Raw.ObjectService rawObjectService;
  private readonly ClassCache classCache;
  private readonly HtmlValueSanitizer htmlValueSanitizer;
  private readonly FileUrlBuilder fileUrlBuilder;

  /// <summary>
  /// Creates the service.
  /// </summary>
  public ObjectService(DbContext dbContext, IEventPublisher eventPublisher, IFileService fileService, ClassCache classCache, HtmlValueSanitizer htmlValueSanitizer, FileUrlBuilder fileUrlBuilder, TimeProvider timeProvider)
  {
    this.dbContext = dbContext;
    this.rawObjectService = new Raw.ObjectService(dbContext, eventPublisher, fileService, timeProvider);
    this.classCache = classCache;
    this.htmlValueSanitizer = htmlValueSanitizer;
    this.fileUrlBuilder = fileUrlBuilder;
  }

  /// <summary>
  /// Returns the class (with the members and API methods) of an object.
  /// </summary>
  /// <param name="objectId">Object ID.</param>
  /// <param name="cancellationToken">Token to cancel the operation.</param>
  /// <returns>Class, or <c>null</c> if the object doesn't exist.</returns>
  public async Task<Class?> GetClassByObjectIdAsync(int objectId, CancellationToken cancellationToken = default)
  {
    int? classId = await this.dbContext.Set<ObjectEntity>().Where(o => o.Id == objectId).Select(o => (int?)o.ClassId).FirstOrDefaultAsync(cancellationToken);

    return classId == null ? null : await this.classCache.GetByIdAsync(classId.Value, cancellationToken);
  }

  /// <summary>
  /// Returns the object (published or not) that has the URL (see <see cref="MemberTypes.Url"/>), with its class, so it
  /// can be got then by the ID (see <see cref="ObjectFilter.Id"/>): the URLs are searched for only once (they
  /// aren't indexed, as the other values).
  /// </summary>
  /// <param name="url">URL of the object (e.g. "/about").</param>
  /// <param name="cancellationToken">Token to cancel the operation.</param>
  /// <returns>Object with its class, or <c>null</c> if no object has the URL.</returns>
  public async Task<ObjectAtUrl?> GetObjectAtUrlAsync(string url, CancellationToken cancellationToken = default)
  {
    var @object = await this.dbContext.Set<Data.Entities.Property>()
      .Where(p => p.Member!.MemberTypeId == MemberTypes.Url && p.StringValue == url)
      .Select(p => new { p.ObjectId, p.Object!.ClassId })
      .FirstOrDefaultAsync(cancellationToken);

    if (@object == null)
      return null;

    Class? @class = await this.classCache.GetByIdAsync(@object.ClassId, cancellationToken);

    return @class == null ? null : new ObjectAtUrl(@object.ObjectId, @class);
  }

  /// <summary>
  /// Returns an object as the type.
  /// </summary>
  /// <typeparam name="T">Type to map the object to.</typeparam>
  /// <param name="id">Object ID.</param>
  /// <param name="cultureId">Culture of the localizable values. The current one if not set.</param>
  /// <param name="cancellationToken">Token to cancel the operation.</param>
  /// <returns>Object, or <c>null</c> if it doesn't exist.</returns>
  public async Task<T?> GetByIdAsync<T>(int id, string? cultureId = null, CancellationToken cancellationToken = default) where T : class, new()
  {
    Class? @class = await this.GetClassByObjectIdAsync(id, cancellationToken);

    if (@class == null)
      return null;

    Dictionary<string, object?>? values = await this.GetByIdAsync(@class, id, cultureId, await this.GetInclusionsAsync(@class, typeof(T), [typeof(T)], cancellationToken), fields: ObjectMapper.GetFields(@class, typeof(T)), cancellationToken: cancellationToken);

    return values == null ? null : ObjectMapper.Map<T>(values);
  }

  /// <summary>
  /// Returns the objects of the class matching the filter.
  /// </summary>
  /// <typeparam name="T">Type to map the objects to.</typeparam>
  /// <param name="filter">Filter. <see cref="ObjectFilter.Class"/> is required.</param>
  /// <param name="sort">
  /// Comma-separated member codes (or "Id", "Created", "Modified"), prefixed with "-" for descending order (e.g.
  /// "-PublishedAt,Title"). Ordered by ID if not set.
  /// </param>
  /// <param name="offset">Number of objects to skip.</param>
  /// <param name="limit">Maximum number of objects. All of them if not set.</param>
  /// <param name="cultureId">Culture of the localizable values. The current one if not set.</param>
  /// <param name="cancellationToken">Token to cancel the operation.</param>
  /// <returns>Objects mapped to the type.</returns>
  /// <exception cref="ArgumentException">The class filter isn't set.</exception>
  /// <exception cref="InvalidOperationException">No class or several classes match the filter.</exception>
  /// <exception cref="FluentValidation.ValidationException">
  /// A filter or the sort refers to an unknown member or doesn't match its type.
  /// </exception>
  public async Task<IEnumerable<T>> GetAllAsync<T>(ObjectFilter filter, string? sort = null, int? offset = null, int? limit = null, string? cultureId = null, CancellationToken cancellationToken = default) where T : class, new()
  {
    Class @class = await this.GetClassAsync(filter, cancellationToken);
    List<Dictionary<string, object?>> objectValues = await this.GetAllAsync(@class, filter, sort, offset, limit, cultureId, await this.GetInclusionsAsync(@class, typeof(T), [typeof(T)], cancellationToken), ObjectMapper.GetFields(@class, typeof(T)), cancellationToken);

    return objectValues.Select(ObjectMapper.Map<T>).ToList();
  }

  /// <summary>
  /// Counts the objects of the class matching the filter.
  /// </summary>
  /// <param name="filter">Filter. <see cref="ObjectFilter.Class"/> is required.</param>
  /// <param name="cultureId">
  /// Culture of the localizable values the filters are applied to. The current one if not set.
  /// </param>
  /// <param name="cancellationToken">Token to cancel the operation.</param>
  /// <returns>Number of matching objects.</returns>
  /// <exception cref="ArgumentException">The class filter isn't set.</exception>
  /// <exception cref="InvalidOperationException">No class or several classes match the filter.</exception>
  /// <exception cref="FluentValidation.ValidationException">
  /// A filter refers to an unknown member or doesn't match its type.
  /// </exception>
  public async Task<int> CountAsync(ObjectFilter filter, string? cultureId = null, CancellationToken cancellationToken = default)
  {
    return await this.CountAsync(await this.GetClassAsync(filter, cancellationToken), filter, cultureId, cancellationToken);
  }

  /// <summary>
  /// Creates an object of the class matching <see cref="ObjectFilter.Class"/> from the matching properties.
  /// The object is a draft unless the type has the "IsPublished" property set to <c>true</c>.
  /// </summary>
  /// <typeparam name="T">Type of the object.</typeparam>
  /// <param name="filter">Filter that selects the class.</param>
  /// <param name="object">Object to create.</param>
  /// <param name="cultureId">Culture of the localizable values. The current one if not set.</param>
  /// <param name="cancellationToken">Token to cancel the operation.</param>
  /// <returns>Created object, with the related objects if the type has them.</returns>
  /// <exception cref="ArgumentException">The class filter isn't set.</exception>
  /// <exception cref="InvalidOperationException">No class or several classes match the filter.</exception>
  /// <exception cref="FluentValidation.ValidationException">A value is invalid.</exception>
  public async Task<T> CreateAsync<T>(ObjectFilter filter, T @object, string? cultureId = null, CancellationToken cancellationToken = default) where T : class, new()
  {
    Class @class = await this.GetClassAsync(filter, cancellationToken);
    Dictionary<string, object?> values = await this.CreateAsync(@class, ObjectMapper.ToValues(@class, @object), cultureId, ObjectMapper.GetIsPublished(@object) ?? false, cancellationToken);

    return (await this.GetResultAsync<T>(@class, values, cultureId, cancellationToken))!;
  }

  /// <summary>
  /// Updates the members matching the type properties, keeping the others.
  /// The publication status changes only if the type has the "IsPublished" property.
  /// </summary>
  /// <typeparam name="T">Type of the object.</typeparam>
  /// <param name="id">Object ID.</param>
  /// <param name="object">Object with the new values.</param>
  /// <param name="cultureId">Culture of the localizable values. The current one if not set.</param>
  /// <param name="cancellationToken">Token to cancel the operation.</param>
  /// <returns>Updated object, or <c>null</c> if it doesn't exist.</returns>
  /// <exception cref="FluentValidation.ValidationException">A value is invalid.</exception>
  public async Task<T?> EditAsync<T>(int id, T @object, string? cultureId = null, CancellationToken cancellationToken = default) where T : class, new()
  {
    Class? @class = await this.GetClassByObjectIdAsync(id, cancellationToken);

    if (@class == null)
      return null;

    Dictionary<string, object?>? values = await this.EditAsync(@class, id, ObjectMapper.ToValues(@class, @object), cultureId, ObjectMapper.GetIsPublished(@object), cancellationToken);

    return values == null ? null : await this.GetResultAsync<T>(@class, values, cultureId, cancellationToken);
  }

  /// <summary>
  /// Deletes an object with the relations of other objects to it.
  /// </summary>
  /// <param name="id">Object ID.</param>
  /// <param name="cancellationToken">Token to cancel the operation.</param>
  /// <returns><c>true</c> if the object is deleted, <c>false</c> if it doesn't exist.</returns>
  public async Task<bool> DeleteAsync(int id, CancellationToken cancellationToken = default)
  {
    Class? @class = await this.GetClassByObjectIdAsync(id, cancellationToken);

    return @class != null && await this.DeleteAsync(@class, id, cancellationToken);
  }

  /// <summary>
  /// Returns an object of the class as its values.
  /// </summary>
  /// <param name="class">Class of the objects, with the members.</param>
  /// <param name="id">Object ID.</param>
  /// <param name="cultureId">
  /// Culture of the localizable values, or <see cref="AllCultures"/>. The current one if not set.
  /// </param>
  /// <param name="inclusions">Relation members whose related objects are included instead of their IDs.</param>
  /// <param name="fields">
  /// Member codes and object fields to return (e.g. "title", "slug"), all of them if not set. The ID, the class
  /// code, and the included relations are always returned. The values of the other members aren't loaded from the
  /// database.
  /// </param>
  /// <param name="cancellationToken">Token to cancel the operation.</param>
  /// <returns>Values of the object, or <c>null</c> if it doesn't exist or belongs to another class.</returns>
  /// <exception cref="ValidationException">A field refers to an unknown member.</exception>
  public async Task<Dictionary<string, object?>?> GetByIdAsync(Class @class, int id, string? cultureId = null, IReadOnlyCollection<RelatedObjectsInclusion>? inclusions = null, IReadOnlyCollection<string>? fields = null, CancellationToken cancellationToken = default)
  {
    cultureId ??= CultureInfo.CurrentCulture.TwoLetterISOLanguageName;

    ObjectFieldSelection? fieldSelection = ObjectValueReader.GetFields(@class, fields, inclusions);
    ObjectEntity? @object = await ObjectValueReader.IncludeProperties(this.GetObjects(@class), fieldSelection).FirstOrDefaultAsync(o => o.Id == id, cancellationToken);

    if (@object == null)
      return null;

    Dictionary<string, object?> values = ObjectValueReader.Read(@class, @object, cultureId, fieldSelection, this.fileUrlBuilder);

    await this.IncludeRelatedObjectsAsync([values], inclusions, cultureId, null, cancellationToken);
    return values;
  }

  /// <summary>
  /// Returns the objects of the class as their values.
  /// </summary>
  /// <param name="class">Class of the objects, with the members.</param>
  /// <param name="filter">
  /// Filters by the object fields and the member codes (its class is ignored). The included related objects are
  /// filtered by its publication status too. Both the published objects and the drafts are returned if it's not set.
  /// </param>
  /// <param name="sort">
  /// Comma-separated member codes (or "id", "created", "modified"), prefixed with "-" for descending order (e.g.
  /// "-publishedAt,title"). Ordered by ID if not set.
  /// </param>
  /// <param name="offset">Number of objects to skip.</param>
  /// <param name="limit">Maximum number of objects. All of them if not set.</param>
  /// <param name="cultureId">
  /// Culture of the localizable values, or <see cref="AllCultures"/>. The current one if not set.
  /// </param>
  /// <param name="inclusions">Relation members whose related objects are included instead of their IDs.</param>
  /// <param name="fields">
  /// Member codes and object fields to return (e.g. "title", "slug"), all of them if not set. The ID, the class
  /// code, and the included relations are always returned. The values of the other members aren't loaded from the
  /// database (e.g. the HTML bodies of a list of articles).
  /// </param>
  /// <param name="cancellationToken">Token to cancel the operation.</param>
  /// <returns>Values of the objects.</returns>
  /// <exception cref="ValidationException">
  /// A filter, the sort, or a field refers to an unknown member or doesn't match its type.
  /// </exception>
  public async Task<List<Dictionary<string, object?>>> GetAllAsync(Class @class, ObjectFilter? filter = null, string? sort = null, int? offset = null, int? limit = null, string? cultureId = null, IReadOnlyCollection<RelatedObjectsInclusion>? inclusions = null, IReadOnlyCollection<string>? fields = null, CancellationToken cancellationToken = default)
  {
    cultureId ??= CultureInfo.CurrentCulture.TwoLetterISOLanguageName;

    ObjectFieldSelection? fieldSelection = ObjectValueReader.GetFields(@class, fields, inclusions);
    string filterCultureId = GetFilterCultureId(cultureId);
    IQueryable<ObjectEntity> objects = ObjectQueryBuilder.Sort(this.GetFilteredObjects(@class, filter, filterCultureId), @class, sort, filterCultureId);

    if (offset != null)
      objects = objects.Skip(offset.Value);

    if (limit != null)
      objects = objects.Take(limit.Value);

    List<ObjectEntity> result = await ObjectValueReader.IncludeProperties(objects, fieldSelection).AsSplitQuery().ToListAsync(cancellationToken);
    List<Dictionary<string, object?>> objectValues = result.Select(o => ObjectValueReader.Read(@class, o, cultureId, fieldSelection, this.fileUrlBuilder)).ToList();

    await this.IncludeRelatedObjectsAsync(objectValues, inclusions, cultureId, filter?.IsPublished, cancellationToken);
    return objectValues;
  }

  /// <summary>
  /// Counts the objects of the class matching the filter.
  /// </summary>
  /// <param name="class">Class of the objects, with the members.</param>
  /// <param name="filter">Filters by the object fields and the member codes (its class is ignored).</param>
  /// <param name="cultureId">
  /// Culture of the localizable values the filters are applied to. The current one if not set.
  /// </param>
  /// <param name="cancellationToken">Token to cancel the operation.</param>
  /// <returns>Number of matching objects.</returns>
  /// <exception cref="ValidationException">A filter refers to an unknown member or doesn't match its type.</exception>
  public async Task<int> CountAsync(Class @class, ObjectFilter? filter = null, string? cultureId = null, CancellationToken cancellationToken = default)
  {
    string filterCultureId = GetFilterCultureId(cultureId ?? CultureInfo.CurrentCulture.TwoLetterISOLanguageName);

    return await this.GetFilteredObjects(@class, filter, filterCultureId).CountAsync(cancellationToken);
  }

  /// <summary>
  /// Returns the URLs of the published objects of all the classes (see <see cref="MemberTypes.Url"/>), e.g. for a
  /// sitemap, with the last change times of the objects.
  /// </summary>
  /// <param name="excludedClassCodes">Codes of the classes whose objects are skipped (compared ignoring case).</param>
  /// <param name="cancellationToken">Token to cancel the operation.</param>
  /// <returns>URLs ordered ordinally.</returns>
  public async Task<List<ObjectUrl>> GetPublishedUrlsAsync(IEnumerable<string>? excludedClassCodes = null, CancellationToken cancellationToken = default)
  {
    var urls = await this.dbContext.Set<Data.Entities.Property>()
      .Where(p => p.Member!.MemberTypeId == MemberTypes.Url && p.StringValue != null && p.StringValue != string.Empty && p.Object!.IsPublished)
      .Select(p => new { Url = p.StringValue!, ClassCode = p.Object!.Class!.Code, p.Object.Modified })
      .ToListAsync(cancellationToken);

    HashSet<string> excluded = new HashSet<string>(excludedClassCodes ?? [], StringComparer.OrdinalIgnoreCase);

    return urls
      .Where(u => !excluded.Contains(u.ClassCode))
      .OrderBy(u => u.Url, StringComparer.Ordinal)
      .Select(u => new ObjectUrl(u.Url, u.Modified))
      .ToList();
  }

  /// <summary>
  /// Creates an object from the values by member codes.
  /// A localizable value is either a string (for the given culture) or an object with the values by culture (e.g.
  /// {"en": "...", "uk": "..."}).
  /// </summary>
  /// <param name="class">Class of the objects, with the members.</param>
  /// <param name="values">
  /// Values by member codes. The object fields (see <see cref="ObjectFields"/>) are ignored.
  /// </param>
  /// <param name="cultureId">
  /// Culture of the localizable values, or <see cref="AllCultures"/>. The current one if not set.
  /// </param>
  /// <param name="isPublished">Whether the object is published rather than a draft.</param>
  /// <param name="cancellationToken">Token to cancel the operation.</param>
  /// <returns>Values of the created object.</returns>
  /// <exception cref="ValidationException">
  /// A code or value is invalid. The failures are named by the member codes in camel case.
  /// </exception>
  public async Task<Dictionary<string, object?>> CreateAsync(Class @class, IReadOnlyDictionary<string, JsonElement> values, string? cultureId = null, bool isPublished = false, CancellationToken cancellationToken = default)
  {
    cultureId ??= CultureInfo.CurrentCulture.TwoLetterISOLanguageName;

    Models.Object @object = new Models.Object { Class = new Class { Id = @class.Id }, IsPublished = isPublished, Properties = [] };

    ObjectValueSetter.Set(@class, @object, values, cultureId, await this.GetCultureIdsAsync(cancellationToken), this.htmlValueSanitizer);

    try
    {
      @object = await this.rawObjectService.CreateAsync(@object, cancellationToken);
    }

    catch (ValidationException e)
    {
      throw RenameFailures(@class, e);
    }

    return (await this.GetByIdAsync(@class, @object.Id, cultureId, cancellationToken: cancellationToken))!;
  }

  /// <summary>
  /// Updates the given values of an object, keeping the members that aren't in the values.
  /// </summary>
  /// <param name="class">Class of the objects, with the members.</param>
  /// <param name="id">Object ID.</param>
  /// <param name="values">
  /// Values by member codes. The object fields (see <see cref="ObjectFields"/>) are ignored.
  /// </param>
  /// <param name="cultureId">
  /// Culture of the localizable values, or <see cref="AllCultures"/>. The current one if not set.
  /// </param>
  /// <param name="isPublished">New publication status. Kept if not set.</param>
  /// <param name="cancellationToken">Token to cancel the operation.</param>
  /// <returns>Values of the updated object, or <c>null</c> if it doesn't exist or belongs to another class.</returns>
  /// <exception cref="ValidationException">
  /// A code or value is invalid. The failures are named by the member codes in camel case.
  /// </exception>
  public async Task<Dictionary<string, object?>?> EditAsync(Class @class, int id, IReadOnlyDictionary<string, JsonElement> values, string? cultureId = null, bool? isPublished = null, CancellationToken cancellationToken = default)
  {
    cultureId ??= CultureInfo.CurrentCulture.TwoLetterISOLanguageName;

    Models.Object? @object = await this.rawObjectService.GetByIdAsync(id, [new InclusionBuilder<Models.Object>().Add(o => o.Properties).ThenAdd(p => p.LocalizedProperties).Build()], cancellationToken);

    if (@object == null || @object.Class?.Id != @class.Id)
      return null;

    if (isPublished != null)
      @object.IsPublished = isPublished.Value;

    ObjectValueSetter.Set(@class, @object, values, cultureId, await this.GetCultureIdsAsync(cancellationToken), this.htmlValueSanitizer);

    try
    {
      await this.rawObjectService.EditAsync(@object, cancellationToken);
    }

    catch (ValidationException e)
    {
      throw RenameFailures(@class, e);
    }

    return await this.GetByIdAsync(@class, id, cultureId, cancellationToken: cancellationToken);
  }

  /// <summary>
  /// Replaces all the values of an object: the members that aren't in the values are cleared, in the culture of the
  /// values (in all the cultures for <see cref="AllCultures"/>, as are the cultures missing in a localizable value).
  /// </summary>
  /// <param name="class">Class of the objects, with the members.</param>
  /// <param name="id">Object ID.</param>
  /// <param name="values">
  /// Values by member codes. The object fields (see <see cref="ObjectFields"/>) are ignored.
  /// </param>
  /// <param name="cultureId">
  /// Culture of the localizable values, or <see cref="AllCultures"/>. The current one if not set.
  /// </param>
  /// <param name="isPublished">New publication status. Kept if not set.</param>
  /// <param name="cancellationToken">Token to cancel the operation.</param>
  /// <returns>
  /// <c>true</c> if the object is updated, <c>false</c> if it doesn't exist or belongs to another class.
  /// </returns>
  /// <exception cref="ValidationException">
  /// A code or value is invalid. The failures are named by the member codes in camel case.
  /// </exception>
  public async Task<bool> ReplaceAsync(Class @class, int id, IReadOnlyDictionary<string, JsonElement> values, string? cultureId = null, bool? isPublished = null, CancellationToken cancellationToken = default)
  {
    List<string> cultureIds = await this.GetCultureIdsAsync(cancellationToken);
    Dictionary<string, JsonElement> allValues = new Dictionary<string, JsonElement>(values);

    foreach (Member member in @class.Members!)
    {
      string? code = values.Keys.FirstOrDefault(k => string.Equals(k, member.Code, StringComparison.OrdinalIgnoreCase));
      if (code == null)
      {
        allValues[member.Code!.ToCamelCase()] = member.IsLocalizable && cultureId == AllCultures
          ? JsonSerializer.SerializeToElement(cultureIds.ToDictionary(c => c, c => (string?)null))
          : JsonSerializer.SerializeToElement<object?>(null);
      }

      // The cultures that aren't in a localizable value are cleared too.
      else if (member.IsLocalizable && values[code].ValueKind == JsonValueKind.Object)
      {
        Dictionary<string, JsonElement> localizations = values[code].Deserialize<Dictionary<string, JsonElement>>()!;

        foreach (string missingCultureId in cultureIds.Where(c => !localizations.ContainsKey(c)))
          localizations[missingCultureId] = JsonSerializer.SerializeToElement<object?>(null);

        allValues[code] = JsonSerializer.SerializeToElement(localizations);
      }
    }

    return await this.EditAsync(@class, id, allValues, cultureId, isPublished, cancellationToken) != null;
  }

  /// <summary>
  /// Deletes an object of the class with the relations of other objects to it.
  /// </summary>
  /// <param name="class">Class the object must belong to.</param>
  /// <param name="id">Object ID.</param>
  /// <param name="cancellationToken">Token to cancel the operation.</param>
  /// <returns>
  /// <c>true</c> if the object is deleted, <c>false</c> if it doesn't exist or belongs to another class.
  /// </returns>
  public async Task<bool> DeleteAsync(Class @class, int id, CancellationToken cancellationToken = default)
  {
    if (!await this.GetObjects(@class).AnyAsync(o => o.Id == id, cancellationToken))
      return false;

    // The object can be deleted by another request in the meantime.
    try
    {
      await this.rawObjectService.DeleteAsync(id, cancellationToken);
      return true;
    }

    catch (ModelNotFoundException)
    {
      return false;
    }
  }

  private IQueryable<ObjectEntity> GetObjects(Class @class)
  {
    return this.dbContext.Set<ObjectEntity>().AsNoTracking().Where(o => o.ClassId == @class.Id);
  }

  // Replaces the related object IDs in the values with the objects themselves, loading the objects of each relation
  // member with a single query. The related objects that aren't found (or are filtered out) are skipped (a single one
  // becomes null).
  private async Task IncludeRelatedObjectsAsync(List<Dictionary<string, object?>> objectValues, IReadOnlyCollection<RelatedObjectsInclusion>? inclusions, string cultureId, BooleanFilter? isPublished, CancellationToken cancellationToken)
  {
    if (inclusions == null || objectValues.Count == 0) return;

    foreach (RelatedObjectsInclusion inclusion in inclusions)
    {
      string key = inclusion.Member.Code!.ToCamelCase();
      List<int> ids = objectValues.SelectMany(r => r[key] switch {
        int objectId => new List<int> { objectId },
        List<int> objectIds => objectIds,
        _ => new List<int>()
      }).Distinct().ToList();

      ObjectFilter filter = new ObjectFilter { Id = new IntegerFilter { In = ids }, IsPublished = inclusion.IsPublishedOnly ? new BooleanFilter { Equals = true } : isPublished };
      Dictionary<int, Dictionary<string, object?>> relatedValues = ids.Count == 0
        ? []
        : (await this.GetAllAsync(inclusion.Class, filter, cultureId: cultureId, inclusions: inclusion.Inclusions, cancellationToken: cancellationToken)).ToDictionary(r => (int)r[ObjectFields.Id]!);

      foreach (Dictionary<string, object?> values in objectValues)
      {
        values[key] = values[key] switch {
          int objectId => relatedValues.GetValueOrDefault(objectId),
          List<int> objectIds => objectIds.Where(relatedValues.ContainsKey).Select(i => relatedValues[i]).ToList(),
          _ => null
        };
      }
    }
  }

  private IQueryable<ObjectEntity> GetFilteredObjects(Class @class, ObjectFilter? filter, string cultureId)
  {
    return ObjectQueryBuilder.Filter(this.GetObjects(@class), @class, filter, cultureId);
  }

  private async Task<List<string>> GetCultureIdsAsync(CancellationToken cancellationToken)
  {
    return await this.dbContext.Set<Core.Data.Entities.Culture>().Select(c => c.Id).ToListAsync(cancellationToken);
  }

  // Maps the saved object, loading it again with the related objects if the type has them.
  private async Task<T?> GetResultAsync<T>(Class @class, Dictionary<string, object?> values, string? cultureId, CancellationToken cancellationToken) where T : class, new()
  {
    List<RelatedObjectsInclusion> inclusions = await this.GetInclusionsAsync(@class, typeof(T), [typeof(T)], cancellationToken);

    if (inclusions.Count == 0)
      return ObjectMapper.Map<T>(values);

    Dictionary<string, object?>? includedValues = await this.GetByIdAsync(@class, (int)values[ObjectFields.Id]!, cultureId, inclusions, fields: ObjectMapper.GetFields(@class, typeof(T)), cancellationToken: cancellationToken);

    return includedValues == null ? null : ObjectMapper.Map<T>(includedValues);
  }

  // Returns the relation members whose related objects are loaded for the properties of the type the objects are mapped
  // to, with the nested ones. The path has the types that are already being loaded, so they aren't included again.
  private async Task<List<RelatedObjectsInclusion>> GetInclusionsAsync(Class @class, Type type, List<Type> path, CancellationToken cancellationToken)
  {
    List<RelatedObjectsInclusion> inclusions = [];

    foreach (PropertyInfo propertyInfo in type.GetProperties(BindingFlags.Public | BindingFlags.Instance))
    {
      Member? member = propertyInfo.CanWrite ? @class.GetMember(propertyInfo.Name) : null;

      if (member == null || !MemberTypes.IsRelation(member.MemberTypeId)) continue;

      Type? relatedType = ObjectMapper.GetRelatedObjectType(propertyInfo.PropertyType);

      if (relatedType == null || path.Contains(relatedType)) continue;

      Class? relatedClass = await this.classCache.GetRelatedClassAsync(member, cancellationToken);

      if (relatedClass != null)
        inclusions.Add(new RelatedObjectsInclusion(member, relatedClass, await this.GetInclusionsAsync(relatedClass, relatedType, [.. path, relatedType], cancellationToken)));
    }

    return inclusions;
  }

  private async Task<Class> GetClassAsync(ObjectFilter filter, CancellationToken cancellationToken)
  {
    if (filter.Class == null)
      throw new ArgumentException("The class filter is required.", nameof(filter));

    return await this.classCache.GetAsync(filter.Class, cancellationToken)
      ?? throw new InvalidOperationException("There is no class matching the filter.");
  }

  // The values are filtered and sorted in a single culture: the given one, or the current one for all the cultures.
  private static string GetFilterCultureId(string cultureId)
  {
    return cultureId == AllCultures ? CultureInfo.CurrentCulture.TwoLetterISOLanguageName : cultureId;
  }

  // The raw object service names the failures by the member codes as they are, so they are converted to camel case, as
  // in the values.
  private static ValidationException RenameFailures(Class @class, ValidationException e)
  {
    return new ValidationException(e.Errors.Select(f => {
      Member? member = @class.GetMember(f.PropertyName);

      return new ValidationFailure(member == null ? f.PropertyName : member.Code!.ToCamelCase(), f.ErrorMessage);
    }));
  }
}
