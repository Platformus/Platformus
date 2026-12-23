// SPDX-FileCopyrightText: Dmitry Sikorsky <dmitry@sikorsky.pro>
// SPDX-License-Identifier: Apache-2.0

using System.Globalization;
using System.Net;
using System.Net.Http.Headers;
using System.Text.Json;
using Microsoft.AspNetCore.WebUtilities;
using Platformus.Content.Admin.Extensions;
using Platformus.Content.Api.Dto;
using Platformus.Content.Filters;
using Platformus.Content.Shared;
using Platformus.Core.Admin.ApiClients;
using Platformus.Core.Admin.ApiClients.Abstractions;
using Platformus.Core.Admin.Services;
using Platformus.Core.Shared.Extensions;

namespace Platformus.Content.Admin.ApiClients;

/// <summary>
/// Works with the objects of a class using the objects API, so they can be filtered and sorted by the member
/// values, and edited by the member codes in camel case in all the cultures.
/// </summary>
public class ObjectApiClient
{
  private readonly HttpClient httpClient;
  private readonly IApiClient1K<int, Class, ClassFilter> classApiClient;

  /// <summary>
  /// Creates the API client.
  /// </summary>
  public ObjectApiClient(HttpClient httpClient, IApiClient1K<int, Class, ClassFilter> classApiClient)
  {
    this.httpClient = httpClient;
    this.classApiClient = classApiClient;
  }

  /// <summary>
  /// Gets a page of the objects of the class.
  /// </summary>
  /// <param name="classSlug">Slug of the class.</param>
  /// <param name="filters">
  /// Filters by the members (e.g. "title.contains" = "abc" or "price.from" = "10"). A list is the same key repeated
  /// (e.g. "id.in" = "3" and "id.in" = "7").
  /// </param>
  /// <param name="sort">Member code in lowercase, prefixed with "-" for descending order (e.g. "-price").</param>
  /// <param name="offset">Number of objects to skip, 0 by default.</param>
  /// <param name="limit">Page size, 10 by default.</param>
  /// <param name="cultureId">
  /// Culture of the localizable values, also used to filter and sort them. The current one if not set.
  /// </param>
  /// <param name="fields">
  /// Members and object fields to get (e.g. the members shown in a list), all of them if not set. The ID is
  /// always returned.
  /// </param>
  /// <param name="cancellationToken">Token to cancel the operation.</param>
  /// <returns>Objects with the paging info, or <c>null</c> if the request failed.</returns>
  public async Task<IPagedEnumerable<ObjectData>?> GetAllAsync(string classSlug, IEnumerable<KeyValuePair<string, string?>> filters, string? sort = null, int? offset = null, int? limit = null, string? cultureId = null, IEnumerable<string>? fields = null, CancellationToken cancellationToken = default)
  {
    List<KeyValuePair<string, string?>> query = [
      .. filters,
      new("sort", sort),
      new("fields", fields == null ? null : string.Join(",", fields)),
      new("offset", (offset ?? 0).ToString(CultureInfo.InvariantCulture)),
      new("limit", (limit ?? 10).ToString(CultureInfo.InvariantCulture)),

      // Otherwise the API uses the server culture, which can differ from the admin panel one.
      new("culture", cultureId ?? CultureInfo.CurrentCulture.TwoLetterISOLanguageName)
    ];

    string uri = QueryHelpers.AddQueryString(GetUrl(classSlug), query.Where(kvp => !string.IsNullOrEmpty(kvp.Value)));
    HttpResponseMessage response = await this.httpClient.GetAsync(uri, cancellationToken);

    if (!response.IsSuccessStatusCode)
      return null;

    IEnumerable<Dictionary<string, JsonElement>>? objects = await response.Content.ReadFromJsonAsync<IEnumerable<Dictionary<string, JsonElement>>>(cancellationToken);

    if (objects == null)
      return null;

    return PagedList<ObjectData>.Create(objects.Select(o => new ObjectData(o)), response);
  }

  /// <summary>
  /// Gets an object of the class.
  /// </summary>
  /// <param name="classSlug">Slug of the class.</param>
  /// <param name="id">Object ID.</param>
  /// <param name="cultureId">
  /// Culture of the localizable values, or "*" for all of them (they are objects with the values by culture then). The
  /// current one if not set.
  /// </param>
  /// <param name="cancellationToken">Token to cancel the operation.</param>
  /// <returns>Object, or <c>null</c> if it doesn't exist or the request failed.</returns>
  public async Task<ObjectData?> GetByIdAsync(string classSlug, int id, string? cultureId = null, CancellationToken cancellationToken = default)
  {
    HttpResponseMessage response = await this.httpClient.GetAsync($"{GetUrl(classSlug)}/{id}?culture={Uri.EscapeDataString(cultureId ?? CultureInfo.CurrentCulture.TwoLetterISOLanguageName)}", cancellationToken);

    return response.IsSuccessStatusCode ? await ReadAsync(response, cancellationToken) : null;
  }

  /// <summary>
  /// Gets the token of the preview of an object: the website shows the object by its URL with the token even if it
  /// isn't published, for a day (see <see cref="Services.WebsiteUrlBuilder"/>).
  /// </summary>
  /// <param name="classSlug">Slug of the class.</param>
  /// <param name="id">Object ID.</param>
  /// <param name="cancellationToken">Token to cancel the operation.</param>
  /// <returns>Token, or <c>null</c> if the user can't manage the objects of the class or the request failed.</returns>
  public async Task<string?> GetPreviewTokenAsync(string classSlug, int id, CancellationToken cancellationToken = default)
  {
    HttpResponseMessage response = await this.httpClient.GetAsync($"{GetUrl(classSlug)}/{id}/preview-token", cancellationToken);

    return response.IsSuccessStatusCode ? (await response.Content.ReadFromJsonAsync<PreviewToken>(cancellationToken))?.Token : null;
  }

  /// <summary>
  /// Creates an object of the class from the values in all the cultures (a localizable value is an object with the
  /// values by culture).
  /// </summary>
  /// <param name="classSlug">Slug of the class.</param>
  /// <param name="values">Values by the member codes in camel case, and "isPublished".</param>
  /// <param name="cancellationToken">Token to cancel the operation.</param>
  /// <returns>
  /// Created object in all the cultures, or a failed result (the errors are shown by the API error handler).
  /// </returns>
  public async Task<ApiResult<ObjectData>> PostAsync(string classSlug, IReadOnlyDictionary<string, object?> values, CancellationToken cancellationToken = default)
  {
    HttpResponseMessage response = await this.httpClient.PostAsJsonAsync($"{GetUrl(classSlug)}?culture=*", values, cancellationToken);

    return response.IsSuccessStatusCode ? ApiResult<ObjectData>.Succeeded(await ReadAsync(response, cancellationToken)) : ApiResult<ObjectData>.Failed();
  }

  /// <summary>
  /// Replaces an object of the class with the values in all the cultures (a localizable value is an object with the
  /// values by culture).
  /// The members that aren't in the values are cleared, and the object is a draft unless "isPublished" is <c>true</c>.
  /// </summary>
  /// <param name="classSlug">Slug of the class.</param>
  /// <param name="id">Object ID.</param>
  /// <param name="values">Values by the member codes in camel case, and "isPublished".</param>
  /// <param name="cancellationToken">Token to cancel the operation.</param>
  /// <returns><c>true</c> if the object is replaced (the errors are shown by the API error handler).</returns>
  public async Task<bool> PutAsync(string classSlug, int id, IReadOnlyDictionary<string, object?> values, CancellationToken cancellationToken = default)
  {
    Dictionary<string, object?> body = new Dictionary<string, object?>(values) { [ObjectFields.Id] = id };
    HttpResponseMessage response = await this.httpClient.PutAsJsonAsync($"{GetUrl(classSlug)}?culture=*", body, cancellationToken);

    return response.IsSuccessStatusCode;
  }

  /// <summary>
  /// Updates the given values of an object of the class in all the cultures (a localizable value is an object with
  /// the values by culture), keeping the other ones.
  /// </summary>
  /// <param name="classSlug">Slug of the class.</param>
  /// <param name="id">Object ID.</param>
  /// <param name="values">Values by the member codes in camel case, or "isPublished".</param>
  /// <param name="cancellationToken">Token to cancel the operation.</param>
  /// <returns><c>true</c> if the object is updated (the errors are shown by the API error handler).</returns>
  public async Task<bool> PatchAsync(string classSlug, int id, IReadOnlyDictionary<string, object?> values, CancellationToken cancellationToken = default)
  {
    object[] operations = [.. values.Select(v => new { op = "replace", path = "/" + v.Key, value = v.Value })];

    using HttpRequestMessage request = new HttpRequestMessage(HttpMethod.Patch, $"{GetUrl(classSlug)}/{id}?culture=*") {
      Content = JsonContent.Create(operations, mediaType: new MediaTypeHeaderValue("application/json-patch+json"))
    };

    using HttpResponseMessage response = await this.httpClient.SendAsync(request, cancellationToken);

    return response.IsSuccessStatusCode;
  }

  /// <summary>
  /// Sets the publication status of an object, keeping its values.
  /// </summary>
  /// <param name="classSlug">Slug of the class.</param>
  /// <param name="id">Object ID.</param>
  /// <param name="isPublished">Whether the object is published rather than a draft.</param>
  /// <param name="cancellationToken">Token to cancel the operation.</param>
  /// <returns><c>true</c> if the status is set (the errors are shown by the API error handler).</returns>
  public async Task<bool> SetIsPublishedAsync(string classSlug, int id, bool isPublished, CancellationToken cancellationToken = default)
  {
    return await this.PatchAsync(classSlug, id, new Dictionary<string, object?> { [ObjectFields.IsPublished] = isPublished }, cancellationToken);
  }

  /// <summary>
  /// Creates a copy of an object as a draft: with the same values in all the cultures, the same related objects, and
  /// the same files (they are referenced, not copied). The URLs are unique, so the copy gets a free one (e.g.
  /// "/about-copy", or "/about-copy-2" if it's used too).
  /// </summary>
  /// <param name="class">Class of the object, with the members.</param>
  /// <param name="id">ID of the object to copy.</param>
  /// <param name="cancellationToken">Token to cancel the operation.</param>
  /// <returns>Created copy, or a failed result (the errors are shown by the API error handler).</returns>
  public async Task<ApiResult<ObjectData>> DuplicateAsync(Class @class, int id, CancellationToken cancellationToken = default)
  {
    ObjectData? @object = await this.GetByIdAsync(@class.Slug!, id, "*", cancellationToken);

    if (@object == null)
      return ApiResult<ObjectData>.Failed();

    Dictionary<string, object?> values = new Dictionary<string, object?> { [ObjectFields.IsPublished] = false };

    // The values are written the same way they are read, except for the files (they are read with their values and set
    // by the IDs) and the URLs.
    foreach (Member member in @class.Members!)
    {
      string code = member.Code!.ToCamelCase();

      if (!@object.TryGetValue(code, out JsonElement value))
        continue;

      if (MemberTypes.IsFile(member.MemberTypeId))
        values[code] = GetFileIds(value);

      else if (member.MemberTypeId == MemberTypes.Url && value.ValueKind == JsonValueKind.String && value.GetString()!.Length != 0)
        values[code] = await this.GetFreeUrlAsync(value.GetString()!, cancellationToken);

      else values[code] = value;
    }

    return await this.PostAsync(@class.Slug!, values, cancellationToken);
  }

  /// <summary>
  /// Deletes an object of the class.
  /// </summary>
  /// <param name="classSlug">Slug of the class.</param>
  /// <param name="id">Object ID.</param>
  /// <param name="cancellationToken">Token to cancel the operation.</param>
  /// <returns><c>true</c> if the object is deleted.</returns>
  public async Task<bool> DeleteAsync(string classSlug, int id, CancellationToken cancellationToken = default)
  {
    return (await this.httpClient.DeleteAsync($"{GetUrl(classSlug)}/{id}", cancellationToken)).IsSuccessStatusCode;
  }

  /// <summary>
  /// Returns the class (with the members) of the objects related by the relation member.
  /// </summary>
  /// <param name="member">Relation member.</param>
  /// <param name="cancellationToken">Token to cancel the operation.</param>
  /// <returns>Related class, or <c>null</c> if it isn't set or can't be loaded.</returns>
  public async Task<Class?> GetRelatedClassAsync(Member member, CancellationToken cancellationToken = default)
  {
    int? classId = member.GetRelatedClassId();

    return classId == null ? null : await this.classApiClient.GetByIdAsync((int)classId, [new InclusionBuilder<Class>().Add(c => c.Members).Build()], cancellationToken);
  }

  /// <summary>
  /// Returns the relations of the objects of all the classes to the objects of the class (e.g. the posts and the
  /// products of a category), ordered by the class plural names.
  /// </summary>
  /// <param name="class">Class of the related objects.</param>
  /// <param name="cancellationToken">Token to cancel the operation.</param>
  /// <returns>Reverse relations, or an empty list if there are none or the classes can't be loaded.</returns>
  public async Task<List<ReverseRelation>> GetReverseRelationsAsync(Class @class, CancellationToken cancellationToken = default)
  {
    IEnumerable<Class> classes = await this.classApiClient.GetAllAsync(sort: "pluralname", limit: 1000, inclusions: [new InclusionBuilder<Class>().Add(c => c.Members).Build()], cancellationToken: cancellationToken) ?? Enumerable.Empty<Class>();

    List<ReverseRelation> reverseRelations = [];

    foreach (Class relatingClass in classes)
    {
      List<Member> members = relatingClass.Members?
        .Where(m => Shared.MemberTypes.IsRelation(m.MemberTypeId) && m.GetRelatedClassId() == @class.Id)
        .OrderBy(m => m.Position)
        .ToList() ?? [];

      reverseRelations.AddRange(members.Select(m => new ReverseRelation(relatingClass, m, members.Count > 1)));
    }

    return reverseRelations;
  }

  /// <summary>
  /// Returns the class objects whose titles contain the text (all of them if it's empty), sorted by title.
  /// </summary>
  /// <param name="class">Class with the members included.</param>
  /// <param name="search">Text to search for.</param>
  /// <param name="offset">Number of the objects to skip (e.g. on the previous pages).</param>
  /// <param name="limit">Maximum number of objects.</param>
  /// <param name="excludedId">ID of the object to exclude (e.g. the edited one).</param>
  /// <param name="cancellationToken">Token to cancel the operation.</param>
  /// <returns>Page of the found objects, or <c>null</c> if the request failed.</returns>
  public async Task<IPagedEnumerable<ObjectData>?> SearchByTitleAsync(Class @class, string? search, int offset, int limit, int? excludedId = null, CancellationToken cancellationToken = default)
  {
    Member? titleMember = @class.GetTitleMember();
    Dictionary<string, string?> filters = [];

    if (excludedId != null)
      filters["id.notequals"] = excludedId.Value.ToString(CultureInfo.InvariantCulture);

    if (titleMember != null && !string.IsNullOrWhiteSpace(search))
      filters[$"{titleMember.Code!.ToLowerInvariant()}.contains"] = search.Trim();

    return await this.GetAllAsync(@class.Slug!, filters, titleMember?.Code?.ToLowerInvariant(), offset, limit, fields: GetTitleFields(titleMember), cancellationToken: cancellationToken);
  }

  /// <summary>
  /// Returns the object titles by ID. The missing objects (e.g. deleted ones) aren't in the result.
  /// </summary>
  /// <param name="class">Class with the members included.</param>
  /// <param name="ids">Object IDs.</param>
  /// <param name="cultureId">Culture of the titles. The current one if not set.</param>
  /// <param name="cancellationToken">Token to cancel the operation.</param>
  /// <returns>Titles by object ID.</returns>
  public async Task<Dictionary<int, string>> GetTitlesAsync(Class @class, IEnumerable<int> ids, string? cultureId = null, CancellationToken cancellationToken = default)
  {
    List<int> distinctIds = ids.Distinct().ToList();

    if (distinctIds.Count == 0)
      return [];

    Member? titleMember = @class.GetTitleMember();
    IPagedEnumerable<ObjectData>? objects = await this.GetAllAsync(
      @class.Slug!,
      distinctIds.Select(i => new KeyValuePair<string, string?>("id.in", i.ToString(CultureInfo.InvariantCulture))),
      limit: distinctIds.Count,
      cultureId: cultureId,
      fields: GetTitleFields(titleMember),
      cancellationToken: cancellationToken
    );

    return objects?.ToDictionary(o => o.Id, o => o.GetTitle(titleMember)) ?? [];
  }

  // Returns the URL of a copy that no other object has: "-copy" is added to the URL ("/" becomes "/copy"), and then
  // a number. A URL is free unless an object is found by it, so the server still checks the URLs of the objects that
  // the user can't get.
  private async Task<string> GetFreeUrlAsync(string url, CancellationToken cancellationToken)
  {
    string copyUrl = url == "/" ? "/copy" : url + "-copy";

    for (int number = 1; ; number++)
    {
      string candidate = number == 1 ? copyUrl : copyUrl + "-" + number.ToString(CultureInfo.InvariantCulture);
      HttpRequestMessage request = new HttpRequestMessage(HttpMethod.Get, $"/api/v1/objects?url={Uri.EscapeDataString(candidate)}&fields={ObjectFields.Id}");

      // A free URL isn't found (404), it isn't an error to show.
      request.Options.Set(ApiErrorHandler.IsSilent, true);

      using HttpResponseMessage response = await this.httpClient.SendAsync(request, cancellationToken);

      if (response.StatusCode != HttpStatusCode.OK)
        return candidate;
    }
  }

  // Only the titles are needed (the ID is always returned).
  private static List<string> GetTitleFields(Member? titleMember)
  {
    return titleMember == null ? [ObjectFields.Id] : [titleMember.Code!.ToLowerInvariant()];
  }

  // The IDs of the files of an image or file member: a list for a multiple one, or a single one (null if there is none).
  private static object? GetFileIds(JsonElement value)
  {
    static string? GetId(JsonElement file) => file.ValueKind == JsonValueKind.Object && file.TryGetProperty("id", out JsonElement id) ? id.GetString() : null;

    return value.ValueKind == JsonValueKind.Array
      ? value.EnumerateArray().Select(GetId).Where(id => id != null).ToList()
      : GetId(value);
  }

  private static string GetUrl(string classSlug)
  {
    return $"/api/v1/objects/{Uri.EscapeDataString(classSlug)}";
  }

  private static async Task<ObjectData?> ReadAsync(HttpResponseMessage response, CancellationToken cancellationToken)
  {
    Dictionary<string, JsonElement>? @object = await response.Content.ReadFromJsonAsync<Dictionary<string, JsonElement>>(cancellationToken);

    return @object == null ? null : new ObjectData(@object);
  }
}
