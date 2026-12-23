// SPDX-FileCopyrightText: Dmitry Sikorsky <dmitry@sikorsky.pro>
// SPDX-License-Identifier: Apache-2.0

using System.Collections;
using System.Globalization;
using System.Text.Json;
using System.Text.Json.Nodes;
using FluentValidation;
using FluentValidation.Results;
using Magicalizer;
using Magicalizer.Filters.Abstractions;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.JsonPatch.SystemTextJson;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Options;
using Platformus.Content.Api.Extensions;
using Platformus.Content.Api.Services;
using Platformus.Content.Domain.Models;
using Platformus.Content.Domain.Services;
using Platformus.Content.Domain.Services.Extensions;
using Platformus.Content.Filters;
using Platformus.Content.Shared;
using Platformus.Content.Shared.Extensions;
using Platformus.Core.Api.Authorization;
using Platformus.Core.Api.Caching;
using Platformus.Core.Shared.Extensions;
using MemberTypes = Platformus.Content.Shared.MemberTypes;

namespace Platformus.Content.Api.Controllers;

/// <summary>
/// JSON API of the objects of the classes.
/// The list supports the filters by the members in the query string (e.g. "?price.from=10&amp;title.contains=abc", or
/// "?id.in=3&amp;id.in=7" for a list), sort, offset, and limit. The members are named by their codes, ignoring case.
/// The lists of the sort, inclusions, and fields are comma-separated or repeated (e.g. "?include=category,tags" or
/// "?include=category&amp;include=tags").
/// The objects are created with POST, replaced with PUT (the ID is in the values), and updated partially with PATCH (a
/// JSON Patch document), as the entities of the other APIs.
/// The methods are allowed to the users with the content permissions or the permissions of the class (e.g.
/// "Content.NewsArticle.View") and, if a method is enabled for the class, to anyone who satisfies its policy.
/// The related objects can be included instead of their IDs (e.g. "?include=category,tags") if the user can get the
/// objects of their classes.
/// The objects can have only some of the fields (e.g. "?fields=title,slug" for a list of articles without their
/// bodies), then the values of the other members aren't loaded at all.
/// The localizable values are in the culture of the "culture" parameter, or in all of them for "*" (e.g. {"en": "...",
/// "uk": "..."}).
/// The objects have the "isPublished" value: it can be set and filtered by (e.g. "?ispublished.equals=true"). The
/// drafts are returned only to the users who can manage the objects of the class (e.g. a preview of a site), the others
/// get the published objects.
/// The objects have the "created" and "modified" times in UTC too: they are set by the server, and the objects can be
/// filtered and sorted by them (e.g. "?modified.from=2026-01-01T00:00:00Z&amp;sort=-created").
/// The objects have the "classCode" of the class of the object too, e.g. to show the objects got by the URLs with the
/// templates of their classes.
/// The objects can be got by the URLs too ("/api/v1/objects?url=/about"), whatever their classes are.
/// The ones who manage the objects get the tokens of their previews, so the website (or the API, e.g. for a site on
/// another platform) shows the drafts by the URLs with them (see <see cref="PreviewTokenService"/>).
/// </summary>
[Route("api/v1/objects/{slug}")]
[ApiExplorerSettings]
public class ObjectsController : ControllerBase
{
  /// <summary>
  /// Policy of getting the objects. The app can extend or replace it, as the other policies.
  /// </summary>
  public const string GetPolicyName = "Object.Get";

  /// <summary>
  /// Policy of getting the objects by the URLs. Anyone satisfies it (the user is just authenticated, e.g. to see the
  /// drafts), the found object is checked by the <see cref="GetPolicyName"/> policy for its class.
  /// </summary>
  public const string GetByUrlPolicyName = "Object.GetByUrl";

  /// <summary>
  /// Policy of creating objects.
  /// </summary>
  public const string PostPolicyName = "Object.Post";

  /// <summary>
  /// Policy of updating objects (replacing them with PUT or patching them with PATCH).
  /// </summary>
  public const string PutPolicyName = "Object.Put";

  /// <summary>
  /// Policy of deleting objects.
  /// </summary>
  public const string DeletePolicyName = "Object.Delete";

  private readonly ObjectService objectService;
  private readonly ClassCache classCache;
  private readonly IAuthorizationPolicyProvider authorizationPolicyProvider;
  private readonly PreviewTokenService previewTokenService;
  private readonly int? maxLimit;

  /// <summary>
  /// Creates the controller.
  /// </summary>
  public ObjectsController(ObjectService objectService, ClassCache classCache, IAuthorizationPolicyProvider authorizationPolicyProvider, PreviewTokenService previewTokenService, IOptions<MagicalizerOptions> magicalizerOptions)
  {
    this.objectService = objectService;
    this.classCache = classCache;
    this.authorizationPolicyProvider = authorizationPolicyProvider;
    this.previewTokenService = previewTokenService;
    this.maxLimit = magicalizerOptions.Value.MaxLimit;
  }

  /// <summary>
  /// Gets the objects of the class.
  /// The paging is returned in the "Paging-Total-Count", "Paging-Offset", and "Paging-Limit" headers.
  /// </summary>
  /// <param name="slug">Slug of the class.</param>
  /// <param name="sort">
  /// Members (or "id", "created", "modified"), comma-separated or repeated, prefixed with "-" for descending order.
  /// Ordered by ID if not set.
  /// </param>
  /// <param name="offset">Number of objects to skip.</param>
  /// <param name="limit">
  /// Maximum number of objects. It can't be greater than <see cref="MagicalizerOptions.MaxLimit"/>, which is used if
  /// it's not set (as in the lists of the other resources).
  /// </param>
  /// <param name="culture">
  /// Culture of the localizable values, or "*" for all of them (see <see cref="ObjectService.AllCultures"/>).
  /// The current one if not set.
  /// </param>
  /// <param name="include">
  /// Relation members whose related objects are included instead of their IDs, comma-separated or repeated (e.g.
  /// "category,tags").
  /// </param>
  /// <param name="fields">
  /// Members and object fields to return, comma-separated or repeated (e.g. "title,slug,created"), all of them if not
  /// set.
  /// The ID, the class code, and the included relations are always returned.
  /// </param>
  /// <param name="cancellationToken">Token to cancel the request.</param>
  /// <returns>
  /// 200 with the objects, 400 if a filter, sort, inclusion, field, offset, or limit is invalid, 403 if a related class
  /// can't be read, or 404 if there is no such class.
  /// </returns>
  [HttpGet]
  [Authorize(Policy = GetPolicyName)]
  public async Task<IActionResult> GetAsync(string slug, string[]? sort = null, int? offset = null, int? limit = null, string? culture = null, string[]? include = null, string[]? fields = null, CancellationToken cancellationToken = default)
  {
    Class? @class = await this.HttpContext.GetClassAsync(this.classCache, slug, cancellationToken);

    if (@class == null)
      return this.NotFound();

    try
    {
      List<RelatedObjectsInclusion>? inclusions = await this.GetInclusionsAsync(@class, include, cancellationToken);

      if (inclusions == null)
        return this.IncludeForbidden();

      if (offset < 0)
        this.ModelState.AddModelError(nameof(offset), "The offset can't be negative.");

      if (limit < 0)
        this.ModelState.AddModelError(nameof(limit), "The limit can't be negative.");

      if (limit > this.maxLimit)
        this.ModelState.AddModelError(nameof(limit), $"The limit can't be greater than {this.maxLimit}.");

      limit ??= this.maxLimit;

      if (!this.ModelState.IsValid)
        return this.ValidationProblem(this.ModelState);

      ObjectFilter filter = ObjectFilterParser.Parse(@class, this.Request.Query);

      // The drafts are visible only to the ones who can manage them, so a filter for the drafts matches nothing (it
      // isn't replaced, as the response would contradict it).
      if (!this.CanManage(@class))
      {
        if (filter.IsPublished?.Equals == false || filter.IsPublished?.IsNull == true)
        {
          this.Response.Headers["Paging-Total-Count"] = "0";
          return this.Ok(new List<Dictionary<string, object?>>());
        }

        filter.IsPublished = new BooleanFilter { Equals = true };
      }

      List<string> sorting = SplitByComma(sort);
      List<Dictionary<string, object?>> objects = await this.objectService.GetAllAsync(@class, filter, sorting.Count == 0 ? null : string.Join(',', sorting), offset, limit, culture, inclusions, ParseFields(fields), cancellationToken);
      int count = await this.objectService.CountAsync(@class, filter, culture, cancellationToken);

      this.Response.Headers["Paging-Total-Count"] = count.ToString(CultureInfo.InvariantCulture);

      if (offset != null)
        this.Response.Headers["Paging-Offset"] = offset.Value.ToString(CultureInfo.InvariantCulture);

      if (limit != null)
        this.Response.Headers["Paging-Limit"] = limit.Value.ToString(CultureInfo.InvariantCulture);

      return this.Ok(objects);
    }

    catch (ValidationException e)
    {
      return this.ValidationProblem(e);
    }
  }

  /// <summary>
  /// Gets an object of the class.
  /// </summary>
  /// <param name="slug">Slug of the class.</param>
  /// <param name="id">Object ID.</param>
  /// <param name="culture">
  /// Culture of the localizable values, or "*" for all of them (see <see cref="ObjectService.AllCultures"/>).
  /// The current one if not set.
  /// </param>
  /// <param name="include">
  /// Relation members whose related objects are included instead of their IDs, comma-separated or repeated (e.g.
  /// "category,tags").
  /// </param>
  /// <param name="fields">
  /// Members and object fields to return, comma-separated or repeated (e.g. "title,slug,created"), all of them if not
  /// set.
  /// The ID, the class code, and the included relations are always returned.
  /// </param>
  /// <param name="preview">
  /// Token of the preview of the object (see <see cref="GetPreviewTokenAsync"/>): the object is returned even if it
  /// isn't published (e.g. to a site that shows the drafts by the links from the admin panel).
  /// </param>
  /// <param name="cancellationToken">Token to cancel the request.</param>
  /// <returns>
  /// 200 with the object, 400 if an inclusion or field is invalid, 403 if a related class can't be read, or 404 if
  /// there is no such class or object.
  /// </returns>
  [HttpGet("{id:int}")]
  [Authorize(Policy = GetPolicyName)]
  public async Task<IActionResult> GetAsync(string slug, int id, string? culture = null, string[]? include = null, string[]? fields = null, string? preview = null, CancellationToken cancellationToken = default)
  {
    Class? @class = await this.HttpContext.GetClassAsync(this.classCache, slug, cancellationToken);

    if (@class == null)
      return this.NotFound();

    return await this.GetSingleAsync(@class, id, culture, include, fields, preview, cancellationToken);
  }

  /// <summary>
  /// Gets the object (of any class) by its URL (see <see cref="MemberTypes.Url"/>), so a site can show the page of any
  /// URL with a single request. The object is returned if the user can get the objects of its class (as by the get
  /// method of the class), and the drafts are returned only to the ones who can manage them (or by the token of the
  /// preview).
  /// </summary>
  /// <param name="url">URL of the object (e.g. "/about").</param>
  /// <param name="culture">
  /// Culture of the localizable values, or "*" for all of them (see <see cref="ObjectService.AllCultures"/>).
  /// The current one if not set.
  /// </param>
  /// <param name="include">
  /// Relation members whose related objects are included instead of their IDs, comma-separated or repeated (e.g.
  /// "category,tags").
  /// </param>
  /// <param name="fields">
  /// Members and object fields to return, comma-separated or repeated (e.g. "title,body"), all of them if not set.
  /// The ID, the class code, and the included relations are always returned.
  /// </param>
  /// <param name="preview">
  /// Token of the preview of the object (see <see cref="GetPreviewTokenAsync"/>): the object is returned even if it
  /// isn't published (e.g. to a site that shows the drafts by the links from the admin panel).
  /// </param>
  /// <param name="cancellationToken">Token to cancel the request.</param>
  /// <returns>
  /// 200 with the object (its "classCode" tells the class), 400 if the URL isn't set or an inclusion or field is
  /// invalid, 403 if a related class can't be read, or 404 if there is no such object or the user can't get it.
  /// </returns>
  [HttpGet("~/api/v1/objects")]
  [Authorize(Policy = GetByUrlPolicyName)]
  public async Task<IActionResult> GetByUrlAsync(string? url, string? culture = null, string[]? include = null, string[]? fields = null, string? preview = null, CancellationToken cancellationToken = default)
  {
    if (string.IsNullOrEmpty(url))
    {
      this.ModelState.AddModelError(nameof(url), "The URL is required.");
      return this.ValidationProblem(this.ModelState);
    }

    ObjectAtUrl? @object = await this.objectService.GetObjectAtUrlAsync(url, cancellationToken);

    // The objects that the user can't get aren't found, so their URLs aren't revealed.
    if (@object == null || !await this.CanGetAsync(@object.Class))
      return this.NotFound();

    return await this.GetSingleAsync(@object.Class, @object.Id, culture, include, fields, preview, cancellationToken);
  }

  /// <summary>
  /// Gets the token of the preview of the object: the website shows the object by its URL with the token (e.g.
  /// "/about?preview=1767225600.Kx3v...") even if it isn't published, for a day (see
  /// <see cref="PreviewTokenService"/>). It's given only to the ones who manage the objects of the class, as only they
  /// get the drafts.
  /// </summary>
  /// <param name="slug">Slug of the class.</param>
  /// <param name="id">ID of the object.</param>
  /// <param name="cancellationToken">Token to cancel the request.</param>
  /// <returns>
  /// 200 with the token, 403 if the user can't manage the objects of the class, or 404 if there is no such class or
  /// object.
  /// </returns>
  [HttpGet("{id:int}/preview-token")]
  [Authorize(Policy = GetPolicyName)]
  public async Task<IActionResult> GetPreviewTokenAsync(string slug, int id, CancellationToken cancellationToken = default)
  {
    Class? @class = await this.HttpContext.GetClassAsync(this.classCache, slug, cancellationToken);

    if (@class == null)
      return this.NotFound();

    if (!this.CanManage(@class))
      return this.Problem(statusCode: StatusCodes.Status403Forbidden, detail: "Only the ones who manage the objects of the class get the previews.");

    if (await this.objectService.CountAsync(@class, new ObjectFilter { Id = new IntegerFilter { Equals = id } }, cancellationToken: cancellationToken) == 0)
      return this.NotFound();

    // A token expires in a day from the moment it's issued, so the response isn't cached.
    ContentCache.ExcludeResponse(this.HttpContext);
    return this.Ok(new Dto.PreviewToken { Token = this.previewTokenService.CreateToken(id) });
  }

  /// <summary>
  /// Creates an object of the class. It's a draft unless "isPublished" is <c>true</c> and the user can manage the
  /// objects of the class (otherwise "isPublished" is ignored). Only the ones who can manage them set the files.
  /// </summary>
  /// <param name="slug">Slug of the class.</param>
  /// <param name="values">
  /// Values of the members. A localizable value is a string for the culture or an object with the values by culture.
  /// </param>
  /// <param name="culture">
  /// Culture of the localizable values, or "*" for all of them (see <see cref="ObjectService.AllCultures"/>).
  /// The current one if not set.
  /// </param>
  /// <param name="cancellationToken">Token to cancel the request.</param>
  /// <returns>
  /// 201 with the created object (and its URL in the "Location" header), 400 if a value is invalid, or 404 if there is
  /// no such class.
  /// </returns>
  [HttpPost]
  [Authorize(Policy = PostPolicyName)]
  public async Task<IActionResult> PostAsync(string slug, [FromBody] Dictionary<string, JsonElement> values, string? culture = null, CancellationToken cancellationToken = default)
  {
    // The body is missing or isn't valid JSON (of the values or the operations).
    if (!this.ModelState.IsValid || values == null)
      return this.ValidationProblem(this.ModelState);

    Class? @class = await this.HttpContext.GetClassAsync(this.classCache, slug, cancellationToken);

    if (@class == null)
      return this.NotFound();

    // The object is a draft unless it's published explicitly, and only the ones who can manage the objects can publish
    // them (e.g. the visitors create the comments, and the editors publish them after a review).
    bool canManage = this.CanManage(@class);
    bool isPublished = canManage && (GetIsPublished(values) ?? false);

    if (!(canManage && await this.CanViewFilesAsync()) && await this.CheckFilesAsync(@class, values, null, false, cancellationToken) is IActionResult problem)
      return problem;

    try
    {
      Dictionary<string, object?> @object = await this.objectService.CreateAsync(@class, values, culture, isPublished, cancellationToken);

      return this.Created(this.Url.Action("Get", new { slug = @class.Slug, id = @object[ObjectFields.Id] }), @object);
    }

    catch (ValidationException e)
    {
      return this.ValidationProblem(e);
    }
  }

  /// <summary>
  /// Replaces an object of the class: the values are the same as on creating it, with the ID, and the members that
  /// aren't in them are cleared (see <see cref="ObjectService.ReplaceAsync"/>). It's a draft unless
  /// "isPublished" is <c>true</c>. The ones who can't manage the objects of the class can replace only the published
  /// objects, and "isPublished" is ignored then (the status is kept), and they can't change the files.
  /// </summary>
  /// <param name="slug">Slug of the class.</param>
  /// <param name="values">
  /// "id" and the values of the members. A localizable value is a string for the culture or an object with the values
  /// by culture.
  /// </param>
  /// <param name="culture">
  /// Culture of the localizable values, or "*" for all of them (see <see cref="ObjectService.AllCultures"/>).
  /// The current one if not set.
  /// </param>
  /// <param name="cancellationToken">Token to cancel the request.</param>
  /// <returns>204, 400 if the ID isn't set or a value is invalid, or 404 if there is no such class or object.</returns>
  [HttpPut]
  [Authorize(Policy = PutPolicyName)]
  public async Task<IActionResult> PutAsync(string slug, [FromBody] Dictionary<string, JsonElement> values, string? culture = null, CancellationToken cancellationToken = default)
  {
    // The body is missing or isn't valid JSON (of the values or the operations).
    if (!this.ModelState.IsValid || values == null)
      return this.ValidationProblem(this.ModelState);

    Class? @class = await this.HttpContext.GetClassAsync(this.classCache, slug, cancellationToken);

    if (@class == null)
      return this.NotFound();

    JsonElement idValue = values.FirstOrDefault(v => string.Equals(v.Key, ObjectFields.Id, StringComparison.OrdinalIgnoreCase)).Value;

    if (idValue.ValueKind != JsonValueKind.Number || !idValue.TryGetInt32(out int id))
    {
      this.ModelState.AddModelError(ObjectFields.Id, "The ID is required.");
      return this.ValidationProblem(this.ModelState);
    }

    if (!await this.CanChangeAsync(@class, id, cancellationToken))
      return this.NotFound();

    bool canManage = this.CanManage(@class);

    if (!(canManage && await this.CanViewFilesAsync()) && await this.CheckFilesAsync(@class, values, id, true, cancellationToken) is IActionResult problem)
      return problem;

    try
    {
      bool isReplaced = await this.objectService.ReplaceAsync(@class, id, values, culture, canManage ? GetIsPublished(values) ?? false : null, cancellationToken);

      return isReplaced ? this.NoContent() : this.NotFound();
    }

    catch (ValidationException e)
    {
      return this.ValidationProblem(e);
    }
  }

  /// <summary>
  /// Updates an object of the class by a JSON Patch document (e.g. [{"op": "replace", "path": "/title", "value":
  /// "..."}]) applied to its object, keeping the other members. The paths are the member codes in camel case and
  /// "isPublished" (and the cultures of the localizable values for "*", e.g. "/title/uk"), the other object fields
  /// can't be changed. The ones who can't manage the objects of the class can update only the published objects,
  /// "isPublished" is ignored then, and they can't change the files.
  /// </summary>
  /// <param name="slug">Slug of the class.</param>
  /// <param name="id">Object ID.</param>
  /// <param name="patch">JSON Patch document.</param>
  /// <param name="culture">
  /// Culture of the localizable values, or "*" for all of them (see <see cref="ObjectService.AllCultures"/>).
  /// The current one if not set.
  /// </param>
  /// <param name="cancellationToken">Token to cancel the request.</param>
  /// <returns>
  /// 204, 400 if an operation or value is invalid, or 404 if there is no such class or object.
  /// </returns>
  [HttpPatch("{id:int}")]
  [Authorize(Policy = PutPolicyName)]
  public async Task<IActionResult> PatchAsync(string slug, int id, [FromBody] JsonPatchDocument patch, string? culture = null, CancellationToken cancellationToken = default)
  {
    // The body is missing or isn't valid JSON (of the values or the operations).
    if (!this.ModelState.IsValid || patch == null)
      return this.ValidationProblem(this.ModelState);

    Class? @class = await this.HttpContext.GetClassAsync(this.classCache, slug, cancellationToken);

    if (@class == null)
      return this.NotFound();

    if (!await this.CanChangeAsync(@class, id, cancellationToken))
      return this.NotFound();

    bool canManage = this.CanManage(@class);
    Dictionary<string, object?>? @object = await this.objectService.GetByIdAsync(@class, id, culture, cancellationToken: cancellationToken);

    if (@object == null)
      return this.NotFound();

    JsonObject original = JsonSerializer.SerializeToNode(@object, JsonSerializerOptions.Web)!.AsObject();
    JsonObject patched = (JsonObject)original.DeepClone();

    patch.ApplyTo(patched, error => this.ModelState.AddModelError(error.Operation?.path ?? string.Empty, error.ErrorMessage));

    if (!this.ModelState.IsValid)
      return this.ValidationProblem(this.ModelState);

    Dictionary<string, JsonElement> values = GetChangedValues(original, patched);

    foreach (string key in values.Keys.Where(k => ObjectFields.Contains(k) && !string.Equals(k, ObjectFields.IsPublished, StringComparison.OrdinalIgnoreCase)))
      this.ModelState.AddModelError(key, $"The '{key}' can't be changed.");

    if (!this.ModelState.IsValid)
      return this.ValidationProblem(this.ModelState);

    if (!(canManage && await this.CanViewFilesAsync()) && await this.CheckFilesAsync(@class, values, id, false, cancellationToken) is IActionResult problem)
      return problem;

    try
    {
      await this.objectService.EditAsync(@class, id, values, culture, canManage ? GetIsPublished(values) : null, cancellationToken);
      return this.NoContent();
    }

    catch (ValidationException e)
    {
      return this.ValidationProblem(e);
    }
  }

  /// <summary>
  /// Deletes an object of the class with the relations of other objects to it. The ones who can't manage the objects of
  /// the class can delete only the published objects.
  /// </summary>
  /// <param name="slug">Slug of the class.</param>
  /// <param name="id">Object ID.</param>
  /// <param name="cancellationToken">Token to cancel the request.</param>
  /// <returns>204, or 404 if there is no such class or object.</returns>
  [HttpDelete("{id:int}")]
  [Authorize(Policy = DeletePolicyName)]
  public async Task<IActionResult> DeleteAsync(string slug, int id, CancellationToken cancellationToken = default)
  {
    Class? @class = await this.HttpContext.GetClassAsync(this.classCache, slug, cancellationToken);

    if (@class == null)
      return this.NotFound();

    if (!await this.CanChangeAsync(@class, id, cancellationToken))
      return this.NotFound();

    return await this.objectService.DeleteAsync(@class, id, cancellationToken) ? this.NoContent() : this.NotFound();
  }

  // Parses the relation members (codes in camel case, comma-separated or repeated, e.g. "category,tags") to include the
  // related objects of.
  // Returns null if the user can't get the objects of a related class, a ValidationException is thrown if there is no
  // such relation member.
  private async Task<List<RelatedObjectsInclusion>?> GetInclusionsAsync(Class @class, string[]? include, CancellationToken cancellationToken)
  {
    List<RelatedObjectsInclusion> inclusions = [];
    List<ValidationFailure> failures = [];

    foreach (string key in SplitByComma(include).Distinct(StringComparer.OrdinalIgnoreCase))
    {
      Member? member = @class.GetMember(key);

      if (member == null || !MemberTypes.IsRelation(member.MemberTypeId))
      {
        failures.Add(new ValidationFailure("include", $"There is no relation '{key}'."));
        continue;
      }

      Class? relatedClass = await this.classCache.GetRelatedClassAsync(member, cancellationToken);

      // The class could be deleted, then the IDs are returned as they are.
      if (relatedClass == null) continue;

      if (!await this.CanGetAsync(relatedClass))
        return null;

      // The drafts of the related class are visible only to the ones who can manage its objects, whatever class they are
      // included in.
      inclusions.Add(new RelatedObjectsInclusion(member, relatedClass, IsPublishedOnly: !this.CanManage(relatedClass)));
    }

    if (failures.Count != 0)
      throw new ValidationException(failures);

    return inclusions;
  }

  // Checks whether the user satisfies the get policy for the class (so can get its objects), the same way as for the
  // class in the route. It's only a check, so the user of the request is kept.
  private async Task<bool> CanGetAsync(Class @class)
  {
    AuthorizationPolicy? policy = await this.authorizationPolicyProvider.GetPolicyAsync(GetPolicyName);

    if (policy == null)
      return false;

    return await this.HttpContext.EvaluatePolicyAsync(policy, @class) != null;
  }

  private IActionResult IncludeForbidden()
  {
    return this.Problem(statusCode: StatusCodes.Status403Forbidden, detail: "The related objects can't be included.");
  }

  // Whether the user can manage the objects of the class (see ClaimsPrincipalExtensions), and see the drafts then.
  private bool CanManage(Class @class)
  {
    return this.User.CanManageObjects(@class.Code);
  }

  // Whether the user can view the files (with the permissions of the files), so can choose them from the file manager.
  private async Task<bool> CanViewFilesAsync()
  {
    AuthorizationPolicy? policy = await this.authorizationPolicyProvider.GetPolicyAsync(PlatformusPolicies.Of<Core.Api.Dto.File>(Magicalizer.Api.Dto.Abstractions.HttpMethod.Get));

    return policy != null && await this.HttpContext.EvaluatePolicyAsync(policy, null) != null;
  }

  // The files of the objects are chosen from the file manager (or uploaded to it) by the ones who manage the objects of
  // the class and can view the files, the others (e.g. the visitors by the public API) can't change them: they could
  // take any file by its ID otherwise (e.g. a private one, or a temporary one an editor has just uploaded, it would be
  // moved to the folder of their object). Returns the problem if the values change the files (of the object if the ID
  // is set), or null. The members that aren't in the values are kept unless the object is replaced.
  private async Task<IActionResult?> CheckFilesAsync(Class @class, IReadOnlyDictionary<string, JsonElement> values, int? id, bool isReplaced, CancellationToken cancellationToken)
  {
    List<Member> fileMembers = @class.Members!.Where(m => MemberTypes.IsFile(m.MemberTypeId)).ToList();

    if (fileMembers.Count == 0)
      return null;

    Dictionary<string, object?>? @object = id == null ? null : await this.objectService.GetByIdAsync(@class, id.Value, cancellationToken: cancellationToken);

    foreach (Member member in fileMembers)
    {
      string? code = values.Keys.FirstOrDefault(k => string.Equals(k, member.Code, StringComparison.OrdinalIgnoreCase));

      if (code == null && !isReplaced)
        continue;

      HashSet<string>? fileIds = code == null ? [] : GetRequestedFileIds(values[code]);

      if (fileIds == null || !fileIds.SetEquals(GetStoredFileIds(@object?.GetValueOrDefault(member.Code!))))
        this.ModelState.AddModelError(member.Code!.ToCamelCase(), "The files can be changed only by the ones who manage the objects and can view the files.");
    }

    return this.ModelState.IsValid ? null : this.ValidationProblem(this.ModelState);
  }

  private IActionResult ValidationProblem(ValidationException e)
  {
    return this.ValidationProblem(new ValidationProblemDetails(
      e.Errors.GroupBy(f => f.PropertyName).ToDictionary(g => g.Key, g => g.Select(f => f.ErrorMessage).ToArray())
    ));
  }

  // Gets the object as the lists are got, so the drafts (the object itself and the included related objects) are
  // visible only to the ones who can manage them. The object itself is visible by the token of its preview too, such a
  // response isn't cached (the token expires).
  private async Task<IActionResult> GetSingleAsync(Class @class, int id, string? culture, string[]? include, string[]? fields, string? preview, CancellationToken cancellationToken)
  {
    try
    {
      List<RelatedObjectsInclusion>? inclusions = await this.GetInclusionsAsync(@class, include, cancellationToken);

      if (inclusions == null)
        return this.IncludeForbidden();

      ObjectFilter filter = new ObjectFilter { Id = new IntegerFilter { Equals = id } };

      if (preview != null)
        ContentCache.ExcludeResponse(this.HttpContext);

      if (!this.CanManage(@class) && !this.previewTokenService.IsValid(id, preview))
        filter.IsPublished = new BooleanFilter { Equals = true };

      List<Dictionary<string, object?>> objects = await this.objectService.GetAllAsync(@class, filter, cultureId: culture, inclusions: inclusions, fields: ParseFields(fields), cancellationToken: cancellationToken);

      return objects.Count == 0 ? this.NotFound() : this.Ok(objects[0]);
    }

    catch (ValidationException e)
    {
      return this.ValidationProblem(e);
    }
  }

  // Whether the user can change or delete the object. The ones who can't manage the objects can't see the drafts, so they
  // can do it only with the published objects (and can't change the status).
  private async Task<bool> CanChangeAsync(Class @class, int id, CancellationToken cancellationToken)
  {
    if (this.CanManage(@class))
      return true;

    ObjectFilter filter = new ObjectFilter { Id = new IntegerFilter { Equals = id }, IsPublished = new BooleanFilter { Equals = true } };

    return await this.objectService.CountAsync(@class, filter, cancellationToken: cancellationToken) != 0;
  }

  // Parses the fields (comma-separated or repeated, e.g. "title,slug"), or returns null if they aren't set (all the
  // fields are returned then).
  private static List<string>? ParseFields(string[]? fields)
  {
    List<string> result = SplitByComma(fields);

    return result.Count == 0 ? null : result;
  }

  // The items of the query parameter values, which are comma-separated or repeated (e.g. "sort=title,-created" or
  // "sort=title&sort=-created").
  private static List<string> SplitByComma(string[]? values)
  {
    return values?.SelectMany(v => v.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)).ToList() ?? [];
  }

  // Returns the values of the patched object that differ from the original one: the removed ones are null, and so are
  // the removed cultures of a localizable value (an object with the values by culture), so they are cleared.
  private static Dictionary<string, JsonElement> GetChangedValues(JsonObject original, JsonObject patched)
  {
    Dictionary<string, JsonElement> values = [];

    foreach (string key in original.Select(p => p.Key).Union(patched.Select(p => p.Key)))
    {
      JsonNode? originalValue = original[key];
      JsonNode? patchedValue = patched.ContainsKey(key) ? patched[key] : null;

      if (JsonNode.DeepEquals(originalValue, patchedValue)) continue;

      if (originalValue is JsonObject originalLocalizations && patchedValue is JsonObject patchedLocalizations)
      {
        foreach (string cultureId in originalLocalizations.Select(l => l.Key).Where(c => !patchedLocalizations.ContainsKey(c)).ToList())
          patchedLocalizations[cultureId] = null;
      }

      values[key] = JsonSerializer.SerializeToElement(patchedValue);
    }

    return values;
  }

  // Gets the publication status from the values (or null if it's not there).
  private static bool? GetIsPublished(Dictionary<string, JsonElement> values)
  {
    JsonElement value = values.FirstOrDefault(v => string.Equals(v.Key, ObjectFields.IsPublished, StringComparison.OrdinalIgnoreCase)).Value;

    return value.ValueKind switch {
      JsonValueKind.True => true,
      JsonValueKind.False => false,
      _ => null
    };
  }

  // Returns the IDs of the files in a value of the request (an ID or an array of them), or null if it's something else.
  private static HashSet<string>? GetRequestedFileIds(JsonElement value)
  {
    return value.ValueKind switch {
      JsonValueKind.Null => [],
      JsonValueKind.String => [value.GetString()!],
      JsonValueKind.Array when value.EnumerateArray().All(i => i.ValueKind == JsonValueKind.String) => [.. value.EnumerateArray().Select(i => i.GetString()!)],
      _ => null
    };
  }

  // Returns the IDs of the files of an object (the values of a file or a list of them, see ObjectFileValues).
  private static HashSet<string> GetStoredFileIds(object? value)
  {
    return value switch {
      ObjectFileValues file => [(string)file[ObjectFileValues.Id]!],
      IEnumerable files => [.. files.OfType<ObjectFileValues>().Select(f => (string)f[ObjectFileValues.Id]!)],
      _ => []
    };
  }
}
