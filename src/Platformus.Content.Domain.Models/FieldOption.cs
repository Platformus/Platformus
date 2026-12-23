// SPDX-FileCopyrightText: Dmitry Sikorsky <dmitry@sikorsky.pro>
// SPDX-License-Identifier: Apache-2.0

using Magicalizer.Domain.Models.Abstractions;
using Platformus.Content.Filters;

namespace Platformus.Content.Domain.Models;

/// <summary>
/// Option to choose from in a radio button or drop-down list field.
/// </summary>
public class FieldOption : IModel<Data.Entities.FieldOption, FieldOptionFilter>
{
  /// <summary>
  /// Option ID.
  /// </summary>
  public int Id { get; set; }

  /// <summary>
  /// Field the option belongs to.
  /// </summary>
  public Field? Field { get; set; }

  /// <summary>
  /// Sort order within the field. Assigned automatically if not set.
  /// </summary>
  public int? Position { get; set; }

  /// <summary>
  /// Localizations (the option value in each culture).
  /// </summary>
  public IEnumerable<LocalizedFieldOption>? LocalizedFieldOptions { get; set; }

  /// <summary>
  /// Creates an empty model.
  /// </summary>
  public FieldOption() { }

  /// <summary>
  /// Creates a model from the entity, mapping all related objects.
  /// </summary>
  public FieldOption(Data.Entities.FieldOption fieldOptionEntity) : this(fieldOptionEntity, mapField: true, mapLocalizedFieldOptions: true) { }

  /// <summary>
  /// Creates a model from the entity. The <c>map*</c> flags skip related objects to avoid circular references.
  /// </summary>
  public FieldOption(Data.Entities.FieldOption fieldOptionEntity, bool mapField = true, bool mapLocalizedFieldOptions = true)
  {
    this.Id = fieldOptionEntity.Id;
    this.Field = mapField ? fieldOptionEntity.Field == null ? new Field { Id = fieldOptionEntity.FieldId } : new Field(fieldOptionEntity.Field, mapFieldOptions: false) : null;
    this.Position = fieldOptionEntity.Position;
    this.LocalizedFieldOptions = mapLocalizedFieldOptions ? fieldOptionEntity.LocalizedFieldOptions?.Select(lfo => new LocalizedFieldOption(lfo, mapFieldOption: false)).ToList() : null;
  }

  /// <inheritdoc/>
  /// <remarks>
  /// Localizations are included, other related objects are referenced by ID only.
  /// </remarks>
  public Data.Entities.FieldOption ToEntity()
  {
    return new Data.Entities.FieldOption {
      Id = this.Id,
      FieldId = this.Field?.Id ?? 0,
      Position = this.Position ?? 0,
      LocalizedFieldOptions = this.LocalizedFieldOptions?.Select(lfo => lfo.ToEntity()).ToList(),
    };
  }
}
