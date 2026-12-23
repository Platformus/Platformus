// SPDX-FileCopyrightText: Dmitry Sikorsky <dmitry@sikorsky.pro>
// SPDX-License-Identifier: Apache-2.0

namespace Platformus.Content.Api.Dto;

/// <summary>
/// Class of a <see cref="DataModel"/>, identified by its code.
/// </summary>
public class DataModelClass
{
  /// <summary>
  /// Whether the class has a single object (e.g. the home page).
  /// </summary>
  public bool IsSingleton { get; set; }

  /// <summary>
  /// Name (e.g. "News article").
  /// </summary>
  public string? Name { get; set; }

  /// <summary>
  /// Plural name (e.g. "News articles"), or null for a singleton.
  /// </summary>
  public string? PluralName { get; set; }

  /// <summary>
  /// Code, unique on a server. The class is matched by it on import.
  /// </summary>
  public string? Code { get; set; }

  /// <summary>
  /// Slug (e.g. "news-articles").
  /// </summary>
  public string? Slug { get; set; }

  /// <summary>
  /// Whether the class is shown in the menu of the admin panel.
  /// </summary>
  public bool IsShownInMenu { get; set; } = true;

  /// <summary>
  /// Name of the Bootstrap icon of the class (e.g. "calendar-event").
  /// </summary>
  public string? Icon { get; set; }

  /// <summary>
  /// Group of the class in the menu (e.g. "Studio"), or null if the class is a top item of the menu.
  /// </summary>
  public string? Group { get; set; }

  /// <summary>
  /// Position of the class among the other ones of its group.
  /// </summary>
  public int? Position { get; set; }

  /// <summary>
  /// Members in their order.
  /// </summary>
  public List<DataModelMember>? Members { get; set; }

  /// <summary>
  /// API methods enabled for everyone or by a policy.
  /// </summary>
  public List<DataModelApiMethod>? ApiMethods { get; set; }
}
