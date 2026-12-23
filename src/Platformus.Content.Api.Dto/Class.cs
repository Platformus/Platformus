// SPDX-FileCopyrightText: Dmitry Sikorsky <dmitry@sikorsky.pro>
// SPDX-License-Identifier: Apache-2.0

using Magicalizer.Api.Dto.Abstractions;
using HttpMethod = Magicalizer.Api.Dto.Abstractions.HttpMethod;

namespace Platformus.Content.Api.Dto;

/// <summary>
/// Class of objects, i.e. a content type (e.g. news article). Defines the members its objects have.
/// </summary>
[Magicalized("/api/v1/classes")]
[AuthorizedOnly($"{nameof(Class)}.{nameof(HttpMethod.Get)}", HttpMethod.Get)]
[AuthorizedOnly($"{nameof(Class)}.{nameof(HttpMethod.Post)}", HttpMethod.Post)]
[AuthorizedOnly($"{nameof(Class)}.{nameof(HttpMethod.Put)}", HttpMethod.Put)]
[AuthorizedOnly($"{nameof(Class)}.{nameof(HttpMethod.Patch)}", HttpMethod.Patch)]
[AuthorizedOnly($"{nameof(Class)}.{nameof(HttpMethod.Delete)}", HttpMethod.Delete)]
public class Class : IDto<Domain.Models.Class>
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
  /// HTTP methods of the content API enabled for the class.
  /// </summary>
  public IEnumerable<ClassApiMethod>? ApiMethods { get; set; }

  /// <summary>
  /// Creates an empty DTO.
  /// </summary>
  public Class() { }

  /// <summary>
  /// Creates a DTO from the model, ordering the members by position.
  /// </summary>
  public Class(Domain.Models.Class classModel)
  {
    this.Id = classModel.Id;
    this.IsSingleton = classModel.IsSingleton;
    this.Name = classModel.Name;
    this.PluralName = classModel.PluralName;
    this.Code = classModel.Code;
    this.Slug = classModel.Slug;
    this.IsShownInMenu = classModel.IsShownInMenu;
    this.Icon = classModel.Icon;
    this.Group = classModel.Group;
    this.Position = classModel.Position;
    this.Members = classModel.Members?.OrderBy(m => m.Position).Select(m => new Member(m)).ToList();
    this.ApiMethods = classModel.ApiMethods?.Select(am => new ClassApiMethod(am)).ToList();
  }

  /// <inheritdoc/>
  /// <remarks>
  /// Related object lists aren't included, they are changed separately.
  /// </remarks>
  public Domain.Models.Class ToModel()
  {
    return new Domain.Models.Class {
      Id = this.Id,
      IsSingleton = this.IsSingleton,
      Name = this.Name,
      PluralName = this.PluralName,
      Code = this.Code,
      Slug = this.Slug,
      IsShownInMenu = this.IsShownInMenu,
      Icon = this.Icon,
      Group = this.Group,
      Position = this.Position
    };
  }
}
