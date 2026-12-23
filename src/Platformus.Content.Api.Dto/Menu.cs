// SPDX-FileCopyrightText: Dmitry Sikorsky <dmitry@sikorsky.pro>
// SPDX-License-Identifier: Apache-2.0

using Magicalizer.Api.Dto.Abstractions;
using HttpMethod = Magicalizer.Api.Dto.Abstractions.HttpMethod;

namespace Platformus.Content.Api.Dto;

/// <summary>
/// Menu (e.g. main menu).
/// </summary>
[Magicalized("/api/v1/menus")]
[AuthorizedOnly($"{nameof(Menu)}.{nameof(HttpMethod.Get)}", HttpMethod.Get)]
[AuthorizedOnly($"{nameof(Menu)}.{nameof(HttpMethod.Post)}", HttpMethod.Post)]
[AuthorizedOnly($"{nameof(Menu)}.{nameof(HttpMethod.Put)}", HttpMethod.Put)]
[AuthorizedOnly($"{nameof(Menu)}.{nameof(HttpMethod.Patch)}", HttpMethod.Patch)]
[AuthorizedOnly($"{nameof(Menu)}.{nameof(HttpMethod.Delete)}", HttpMethod.Delete)]
public class Menu : IDto<Domain.Models.Menu>
{
  /// <summary>
  /// Menu ID.
  /// </summary>
  public int Id { get; set; }

  /// <summary>
  /// Display name.
  /// </summary>
  public string? Name { get; set; }

  /// <summary>
  /// Unique code (e.g. "Main").
  /// </summary>
  public string? Code { get; set; }

  /// <summary>
  /// Maximum nesting level of the items (1 allows top-level items only).
  /// </summary>
  public int MaxDepth { get; set; } = 3;

  /// <summary>
  /// Items of all levels.
  /// </summary>
  public IEnumerable<MenuItem>? MenuItems { get; set; }

  /// <summary>
  /// Creates an empty DTO.
  /// </summary>
  public Menu() { }

  /// <summary>
  /// Creates a DTO from the model.
  /// </summary>
  public Menu(Domain.Models.Menu menuModel)
  {
    this.Id = menuModel.Id;
    this.Name = menuModel.Name;
    this.Code = menuModel.Code;
    this.MaxDepth = menuModel.MaxDepth;
    this.MenuItems = menuModel.MenuItems?.Select(mi => new MenuItem(mi)).ToList();
  }

  /// <inheritdoc/>
  /// <remarks>
  /// Related object lists aren't included, they are changed separately.
  /// </remarks>
  public Domain.Models.Menu ToModel()
  {
    return new Domain.Models.Menu {
      Id = this.Id,
      Name = this.Name,
      Code = this.Code,
      MaxDepth = this.MaxDepth
    };
  }
}
