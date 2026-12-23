// SPDX-FileCopyrightText: Dmitry Sikorsky <dmitry@sikorsky.pro>
// SPDX-License-Identifier: Apache-2.0

using Magicalizer.Domain.Models.Abstractions;
using Platformus.Core.Filters;

namespace Platformus.Core.Domain.Models;

/// <summary>
/// Language the content is localized to.
/// </summary>
public class Culture : IModel<Data.Entities.Culture, CultureFilter>
{
  /// <summary>
  /// Two-letter ISO language code (e.g. "en").
  /// </summary>
  public string Id { get; set; } = null!;

  /// <summary>
  /// Display name (e.g. "English").
  /// </summary>
  public string? Name { get; set; }

  /// <summary>
  /// Whether it's the default culture of the content: the sites and the API use it when the language of the visitor
  /// isn't supported, and the admin panel edits the content in it first. There is one default culture.
  /// </summary>
  public bool IsDefault { get; set; }

  /// <summary>
  /// Creates an empty model.
  /// </summary>
  public Culture() { }

  /// <summary>
  /// Creates a model from the entity.
  /// </summary>
  public Culture(Data.Entities.Culture cultureEntity)
  {
    this.Id = cultureEntity.Id;
    this.Name = cultureEntity.Name;
    this.IsDefault = cultureEntity.IsDefault;
  }

  /// <inheritdoc/>
  public Data.Entities.Culture ToEntity()
  {
    return new Data.Entities.Culture {
      Id = this.Id,
      Name = this.Name!,
      IsDefault = this.IsDefault
    };
  }
}
