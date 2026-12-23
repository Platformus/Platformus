// SPDX-FileCopyrightText: Dmitry Sikorsky <dmitry@sikorsky.pro>
// SPDX-License-Identifier: Apache-2.0

using System.Globalization;
using FluentValidation;
using FluentValidation.Results;
using Magicalizer.Domain;
using Magicalizer.Domain.Services.Abstractions;
using Microsoft.EntityFrameworkCore;
using Platformus.Content.Domain.Models;
using Platformus.Content.Shared;
using Platformus.Core.Data.Extensions;
using Platformus.Core.Domain.Services.Abstractions;
using Platformus.Core.Domain.Services.Abstractions.Events;
using Platformus.Core.Domain.Services.Events;

namespace Platformus.Content.Domain.Services.Raw;

/// <summary>
/// Service of the raw objects (as they are stored, with the properties), the objects are worked with through
/// <see cref="Services.ObjectService"/>. Validates the property values against the member parameters and keeps the
/// relations consistent: the relations to a deleted object are deleted with it. The related objects themselves are never
/// deleted with it, even if nothing relates to them anymore.
/// The changes are published as the model events (see
/// <see cref="EventPublishingService{TKey, TEntity, TModel, TFilter}"/>).
/// The creation and last change times are set here, the passed ones are ignored.
/// </summary>
internal sealed class ObjectService : EventPublishingService<int, Data.Entities.Object, Models.Object, Filters.Raw.ObjectFilter>
{
  private readonly IFileService fileService;
  private readonly TimeProvider timeProvider;

  /// <inheritdoc/>
  protected override IEnumerable<IInclusion<Models.Object>>? EventInclusions => [new InclusionBuilder<Models.Object>().Add(o => o.Properties).ThenAdd(p => p.LocalizedProperties).Build()];

  /// <summary>
  /// Creates the service.
  /// </summary>
  public ObjectService(DbContext dbContext, IEventPublisher eventPublisher, IFileService fileService, TimeProvider timeProvider) : base(dbContext, eventPublisher)
  {
    this.fileService = fileService;
    this.timeProvider = timeProvider;
  }

  /// <inheritdoc/>
  /// <remarks>
  /// Validates the property values first. A singleton class can't have another object.
  /// </remarks>
  /// <exception cref="ValidationException">
  /// A property value is invalid (the failures are named by the member codes), or the singleton class already has an object.
  /// </exception>
  public override async Task<Models.Object> CreateAsync(Models.Object @object, CancellationToken cancellationToken = default)
  {
    int classId = @object.Class?.Id ?? 0;

    // A singleton class (e.g. the home page) has one object at most.
    if (await this.dbContext.Set<Data.Entities.Object>().AnyAsync(o => o.ClassId == classId && o.Class!.IsSingleton, cancellationToken))
      throw new ValidationException([new ValidationFailure("Class", "The class can have one object only, and it already exists.")]);

    await this.ValidatePropertiesAsync(classId, 0, @object.Properties, cancellationToken);

    @object.Created = @object.Modified = this.timeProvider.GetUtcNow().UtcDateTime;

    Models.Object? createdObject = null;

    // The files are moved in the same transaction, so the event is published with their final paths. They are moved
    // last and aren't canceled, as the moved files can't be rolled back with the records.
    await this.dbContext.InTransactionAsync(async () => {
      createdObject = await base.CreateAsync(@object, cancellationToken);
      await this.MoveTemporaryFilesAsync(createdObject.Id, CancellationToken.None);
    }, cancellationToken);

    return createdObject!;
  }

  /// <inheritdoc/>
  /// <remarks>
  /// If the properties are set, validates and replaces them (the properties of the removed values of the members that
  /// can have several ones, e.g. relations, are deleted), otherwise keeps them.
  /// </remarks>
  /// <exception cref="ValidationException">A property value is invalid. The failures are named by the member codes.</exception>
  public override async Task EditAsync(Models.Object @object, CancellationToken cancellationToken = default)
  {
    List<Property>? properties = @object.Properties?.ToList();
    int classId = await this.dbContext.Set<Data.Entities.Object>().Where(o => o.Id == @object.Id).Select(o => o.ClassId).FirstOrDefaultAsync(cancellationToken);

    if (properties != null)
      await this.ValidatePropertiesAsync(classId, @object.Id, properties, cancellationToken);

    // The creation time isn't saved on update (see the database context), so only the last change time is set.
    @object.Modified = this.timeProvider.GetUtcNow().UtcDateTime;
    @object.Properties = null;

    await this.dbContext.InTransactionAsync(async () => {
      await base.EditAsync(@object, cancellationToken);

      if (properties == null) return;

      List<(Data.Entities.Property Property, List<Data.Entities.LocalizedProperty>? LocalizedProperties)> items = properties.Select(p => {
        Data.Entities.Property property = p.ToEntity();
        List<Data.Entities.LocalizedProperty>? localizedProperties = property.LocalizedProperties?.ToList();

        property.ObjectId = @object.Id;
        property.LocalizedProperties = null;
        return (property, localizedProperties);
      }).ToList();

      // The members that can have several values have a property per value (e.g. per related object), so the properties
      // of the removed values are deleted (the properties of the other members are never removed, only changed).
      // The types are taken each time, as the modules can add their own ones.
      string[] multiValueMemberTypeIds = [.. MemberTypes.All.Where(mt => mt.CanBeMultiple).Select(mt => mt.Id)];
      List<int> multiValueMemberIds = await this.dbContext.Set<Data.Entities.Member>()
        .Where(m => m.ClassId == classId && multiValueMemberTypeIds.Contains(m.MemberTypeId))
        .Select(m => m.Id)
        .ToListAsync(cancellationToken);

      List<int> keptPropertyIds = items.Where(i => i.Property.Id != 0 && multiValueMemberIds.Contains(i.Property.MemberId)).Select(i => i.Property.Id).ToList();

      await this.dbContext.Set<Data.Entities.Property>()
        .Where(p => p.ObjectId == @object.Id && multiValueMemberIds.Contains(p.MemberId) && !keptPropertyIds.Contains(p.Id))
        .ExecuteDeleteAsync(cancellationToken);

      foreach ((Data.Entities.Property Property, List<Data.Entities.LocalizedProperty>? LocalizedProperties) item in items)
      {
        if (item.Property.Id == 0)
          this.dbContext.Add(item.Property);

        else this.dbContext.Entry(item.Property).State = EntityState.Modified;
      }

      await this.dbContext.SaveChangesAsync(cancellationToken);

      List<int> propertyIds = items.Where(i => i.LocalizedProperties != null).Select(i => i.Property.Id).ToList();
      List<Data.Entities.LocalizedProperty> localizedProperties = items.Where(i => i.LocalizedProperties != null).SelectMany(i => {
        i.LocalizedProperties!.ForEach(lp => lp.PropertyId = i.Property.Id);
        return i.LocalizedProperties!;
      }).ToList();

      await this.dbContext.ReplaceAsync(lp => propertyIds.Contains(lp.PropertyId), localizedProperties, cancellationToken);

      // The files are moved in the same transaction, so the event is published with their final paths. They are moved
      // last and aren't canceled, as the moved files can't be rolled back with the records.
      await this.MoveTemporaryFilesAsync(@object.Id, CancellationToken.None);
    }, cancellationToken);
  }

  /// <inheritdoc/>
  /// <remarks>
  /// Deletes the relations of other objects to it too (the database doesn't cascade them, as they are the second path
  /// from the properties to the objects). The related objects stay.
  /// </remarks>
  public override async Task DeleteAsync(int id, CancellationToken cancellationToken = default)
  {
    await this.dbContext.InTransactionAsync(async () => {
      await this.dbContext.Set<Data.Entities.Property>().Where(p => p.ObjectValueId == id).ExecuteDeleteAsync(cancellationToken);
      await base.DeleteAsync(id, cancellationToken);
    }, cancellationToken);
  }

  // Checks the property values against the class member parameters, a ValidationException is thrown if a value is
  // invalid. The failures are named by the member codes and have the messages with the member names (e.g. "Title: The
  // value is required"). The URLs must not be used by other objects than the validated one (0 for a new one).
  private async Task ValidatePropertiesAsync(int classId, int objectId, IEnumerable<Property>? properties, CancellationToken cancellationToken)
  {
    var members = await this.dbContext.Set<Data.Entities.Member>()
      .Where(m => m.ClassId == classId)
      .Select(m => new { m.Id, m.Name, m.Code, m.MemberTypeId, m.Parameters, m.IsLocalizable })
      .ToListAsync(cancellationToken);

    List<string> cultureIds = await this.dbContext.Set<Core.Data.Entities.Culture>().Select(c => c.Id).ToListAsync(cancellationToken);
    List<ValidationFailure> failures = [];

    // The values of the image and file members are checked by the names of their files (e.g. the extensions).
    List<string> fileIds = properties?
      .Select(p => p.FileValueId)
      .Where(id => id != null)
      .Select(id => id!)
      .Distinct()
      .ToList() ?? [];

    Dictionary<string, string> filenames = await this.dbContext.Set<Core.Data.Entities.File>()
      .Where(f => fileIds.Contains(f.Id) && !f.IsFolder)
      .ToDictionaryAsync(f => f.Id, f => f.Name, cancellationToken);

    foreach (var member in members)
    {
      PropertyValueError? error;

      if (MemberTypes.IsRelation(member.MemberTypeId))
        error = await this.ValidateRelationsAsync(member.Parameters, properties?.Where(p => p.Member?.Id == member.Id).ToList() ?? [], cancellationToken);

      // The images and files are checked by the names of their files.
      else if (MemberTypes.IsFile(member.MemberTypeId))
      {
        List<string> fileValueIds = properties?.Where(p => p.Member?.Id == member.Id && p.FileValueId != null).Select(p => p.FileValueId!).ToList() ?? [];

        error = PropertyValueValidator.ValidateCount(member.Parameters, fileValueIds.Count) ?? fileValueIds
          .Select(id => filenames.TryGetValue(id, out string? filename) ? PropertyValueValidator.Validate(member.MemberTypeId, member.Parameters, filename, null, null) : new PropertyValueError(PropertyValueError.MissingFile))
          .FirstOrDefault(e => e != null);
      }

      else if (member.MemberTypeId == MemberTypes.Choice)
      {
        List<string> values = properties?.Where(p => p.Member?.Id == member.Id && !string.IsNullOrEmpty(p.StringValue)).Select(p => p.StringValue!).ToList() ?? [];

        error = PropertyValueValidator.ValidateCount(member.Parameters, values.Count) ?? values
          .Select(v => PropertyValueValidator.Validate(member.MemberTypeId, member.Parameters, v, null, null))
          .FirstOrDefault(e => e != null);
      }

      else
      {
        Property? property = properties?.FirstOrDefault(p => p.Member?.Id == member.Id);
        IEnumerable<PropertyValueError?> errors = member.IsLocalizable
          ? cultureIds.Select(cultureId => PropertyValueValidator.Validate(member.MemberTypeId, member.Parameters, property?.LocalizedProperties?.FirstOrDefault(lp => lp.Culture?.Id == cultureId)?.StringValue, null, null))
          : [PropertyValueValidator.Validate(member.MemberTypeId, member.Parameters, property?.StringValue, property?.DecimalValue, property?.DateTimeValue)];

        error = errors.FirstOrDefault(e => e != null);

        if (error == null && member.MemberTypeId == MemberTypes.Url && !string.IsNullOrEmpty(property?.StringValue))
          error = await this.ValidateUrlUniquenessAsync(objectId, property.StringValue, cancellationToken);
      }

      if (error != null)
        failures.Add(new ValidationFailure(member.Code, $"{member.Name}: {error.GetMessage()}"));
    }

    if (failures.Count != 0)
      throw new ValidationException(failures);
  }

  // Moves the files of the image and file members that are in the temporary folder (they are uploaded by a form before
  // the object is saved) into the folders of the members (see MemberTypeParameters.Folder and Subfolder, e.g.
  // "applicants/42"). They are moved only in the file manager, and they are private there only if the folder is.
  private async Task MoveTemporaryFilesAsync(int objectId, CancellationToken cancellationToken)
  {
    var items = await this.dbContext.Set<Data.Entities.Property>()
      .Where(p => p.ObjectId == objectId && p.FileValue != null && p.FileValue.Parent!.ParentId == null && p.FileValue.Parent.Name == IFileService.TempFolderName)
      .Select(p => new { p.Member!.Name, p.Member.Code, p.Member.Parameters, FileValueId = p.FileValueId! })
      .ToListAsync(cancellationToken);
    DateTime now = this.timeProvider.GetUtcNow().UtcDateTime;
    HashSet<string> checkedFolderIds = [];

    foreach (var item in items)
    {
      string? folderId = JsonParameters.GetString(item.Parameters, MemberTypeParameters.Folder);
      string subfolder = (JsonParameters.GetString(item.Parameters, MemberTypeParameters.Subfolder) ?? string.Empty)
        .Replace("{objectId}", objectId.ToString(CultureInfo.InvariantCulture))
        .Replace("{yyyy}", now.ToString("yyyy", CultureInfo.InvariantCulture))
        .Replace("{MM}", now.ToString("MM", CultureInfo.InvariantCulture))
        .Replace("{dd}", now.ToString("dd", CultureInfo.InvariantCulture));

      // The folder could be deleted after it's chosen, the member must have another one then. It's checked once, as
      // the files of a multiple member go to the same folder.
      if (folderId != null && checkedFolderIds.Add(folderId) && (await this.fileService.GetByIdAsync(folderId, cancellationToken: cancellationToken))?.IsFolder != true)
        throw new ValidationException([new ValidationFailure(item.Code, $"{item.Name}: the folder of the files is deleted, choose another one in the settings of the member.")]);

      await this.fileService.MoveAsync(item.FileValueId, folderId, subfolder, cancellationToken);
    }
  }

  // Checks that the URL isn't used by another object (of any class, as the websites find the objects by it).
  private async Task<PropertyValueError?> ValidateUrlUniquenessAsync(int objectId, string url, CancellationToken cancellationToken)
  {
    bool isUsed = await this.dbContext.Set<Data.Entities.Property>()
      .AnyAsync(p => p.ObjectId != objectId && p.Member!.MemberTypeId == MemberTypes.Url && p.StringValue == url, cancellationToken);

    return isUsed ? new PropertyValueError(PropertyValueError.UniqueUrl) : null;
  }

  // Checks the related objects: their count and that they belong to the member's class.
  private async Task<PropertyValueError?> ValidateRelationsAsync(string? parameters, List<Property> properties, CancellationToken cancellationToken)
  {
    List<int> objectIds = properties.Where(p => p.ObjectValueId != null).Select(p => p.ObjectValueId!.Value).ToList();
    PropertyValueError? countError = PropertyValueValidator.ValidateCount(parameters, objectIds.Count);

    if (countError != null || objectIds.Count == 0)
      return countError;

    int? classId = JsonParameters.GetInteger(parameters, MemberTypeParameters.Class);
    int validCount = await this.dbContext.Set<Data.Entities.Object>().CountAsync(o => objectIds.Contains(o.Id) && o.ClassId == classId, cancellationToken);

    return validCount == objectIds.Distinct().Count() ? null : new PropertyValueError(PropertyValueError.Class);
  }
}
