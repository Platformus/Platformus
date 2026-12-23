// SPDX-FileCopyrightText: Dmitry Sikorsky <dmitry@sikorsky.pro>
// SPDX-License-Identifier: Apache-2.0

using Magicalizer.Domain.Models.Abstractions;
using Platformus.Content.Filters;

namespace Platformus.Content.Domain.Models;

/// <summary>
/// Class of objects, i.e. a content type (e.g. news article). Defines the members its objects have.
/// </summary>
public class Class : IModel<Data.Entities.Class, ClassFilter>
{
  /// <summary>
  /// Class ID.
  /// </summary>
  public int Id { get; set; }

  /// <summary>
  /// Whether the class has a single object (e.g. the home page): the admin panel opens its form
  /// instead of a list, and another object can't be created.
  /// </summary>
  public bool IsSingleton { get; set; }

  /// <summary>
  /// Name (e.g. "News article" or "Home page"), shown for an object of the class and, for a singleton, in the menu.
  /// </summary>
  public string? Name { get; set; }

  /// <summary>
  /// Plural name (e.g. "News articles"), shown for the list of the objects (e.g. in the menu), or null for a singleton
  /// (it has no list).
  /// </summary>
  public string? PluralName { get; set; }

  /// <summary>
  /// Unique code, used in code (e.g. "NewsArticle").
  /// </summary>
  public string? Code { get; set; }

  /// <summary>
  /// Unique slug: the segment of the URLs of the objects in the content API and the admin panel (e.g. "news-articles").
  /// </summary>
  public string? Slug { get; set; }

  /// <summary>
  /// Whether the class is shown in the admin panel menu. The objects of a hidden class are found by their relations
  /// (e.g. the posts by their category).
  /// </summary>
  public bool IsShownInMenu { get; set; } = true;

  /// <summary>
  /// Name of the Bootstrap icon of the class (e.g. "calendar-event"), shown in the menu, or null if it has no icon.
  /// </summary>
  public string? Icon { get; set; }

  /// <summary>
  /// Group of the class (e.g. "Studio"), or null if the class is a top item of the menu. The classes of a group are one
  /// dropdown of the menu, with the links of the modules with the same code (e.g. "Content" or "Configuration"), and
  /// the group starts the breadcrumbs of their objects.
  /// </summary>
  public string? Group { get; set; }

  /// <summary>
  /// Position of the class among the other ones of its group (the classes without the positions are the last), e.g. in
  /// the menu.
  /// </summary>
  public int? Position { get; set; }

  /// <summary>
  /// Members of the class.
  /// </summary>
  public IEnumerable<Member>? Members { get; set; }

  /// <summary>
  /// Objects of the class.
  /// </summary>
  public IEnumerable<Object>? Objects { get; set; }

  /// <summary>
  /// HTTP methods of the content API enabled for the class.
  /// </summary>
  public IEnumerable<ClassApiMethod>? ApiMethods { get; set; }

  /// <summary>
  /// Creates an empty model.
  /// </summary>
  public Class() { }

  /// <summary>
  /// Creates a model from the entity, mapping all related objects.
  /// </summary>
  public Class(Data.Entities.Class classEntity) : this(classEntity, mapMembers: true, mapObjects: true) { }

  /// <summary>
  /// Creates a model from the entity. The <c>map*</c> flags skip related objects to avoid circular references.
  /// </summary>
  public Class(Data.Entities.Class classEntity, bool mapMembers = true, bool mapObjects = true)
  {
    this.Id = classEntity.Id;
    this.IsSingleton = classEntity.IsSingleton;
    this.Name = classEntity.Name;
    this.PluralName = classEntity.PluralName;
    this.Code = classEntity.Code;
    this.Slug = classEntity.Slug;
    this.IsShownInMenu = classEntity.IsShownInMenu;
    this.Icon = classEntity.Icon;
    this.Group = classEntity.Group;
    this.Position = classEntity.Position;
    this.Members = mapMembers ? classEntity.Members?.Select(m => new Member(m, mapClass: false)).ToList() : null;
    this.Objects = mapObjects ? classEntity.Objects?.Select(o => new Object(o, mapClass: false)).ToList() : null;
    this.ApiMethods = classEntity.ApiMethods?.Select(am => new ClassApiMethod(am, mapClass: false)).ToList();
  }

  /// <inheritdoc/>
  /// <remarks>
  /// Related objects aren't included.
  /// </remarks>
  public Data.Entities.Class ToEntity()
  {
    return new Data.Entities.Class {
      Id = this.Id,
      IsSingleton = this.IsSingleton,
      Name = this.Name!,
      PluralName = this.PluralName,
      Code = this.Code!,
      Slug = this.Slug!,
      IsShownInMenu = this.IsShownInMenu,
      Icon = this.Icon,
      Group = this.Group,
      Position = this.Position
    };
  }
}
