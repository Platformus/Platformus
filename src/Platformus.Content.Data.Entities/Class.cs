// SPDX-FileCopyrightText: Dmitry Sikorsky <dmitry@sikorsky.pro>
// SPDX-License-Identifier: Apache-2.0

using Magicalizer.Data.Entities.Abstractions;

namespace Platformus.Content.Data.Entities;

/// <summary>
/// Class of objects, i.e. a content type (e.g. news article). Defines the members its objects have.
/// </summary>
public class Class : IEntity<int>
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
  public string Name { get; set; } = null!;

  /// <summary>
  /// Plural name (e.g. "News articles"), shown for the list of the objects (e.g. in the menu), or null for a singleton
  /// (it has no list).
  /// </summary>
  public string? PluralName { get; set; }

  /// <summary>
  /// Unique code, used in code (e.g. "NewsArticle").
  /// </summary>
  public string Code { get; set; } = null!;

  /// <summary>
  /// Unique slug: the segment of the URLs of the objects in the content API and the admin panel (e.g. "news-articles").
  /// </summary>
  public string Slug { get; set; } = null!;

  /// <summary>
  /// Whether the class is shown in the admin panel menu. The objects of a hidden class are found by their relations
  /// (e.g. the posts by their category).
  /// </summary>
  public bool IsShownInMenu { get; set; }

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
  public virtual ICollection<Member>? Members { get; set; }

  /// <summary>
  /// Objects of the class.
  /// </summary>
  public virtual ICollection<Object>? Objects { get; set; }

  /// <summary>
  /// HTTP methods of the content API enabled for the class.
  /// </summary>
  public virtual ICollection<ClassApiMethod>? ApiMethods { get; set; }
}
