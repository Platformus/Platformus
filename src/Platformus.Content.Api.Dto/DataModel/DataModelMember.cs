// SPDX-FileCopyrightText: Dmitry Sikorsky <dmitry@sikorsky.pro>
// SPDX-License-Identifier: Apache-2.0

using System.Text.Json.Nodes;

namespace Platformus.Content.Api.Dto;

/// <summary>
/// Member of a <see cref="DataModelClass"/>, identified by its code within the class.
/// </summary>
public class DataModelMember
{
  /// <summary>
  /// Name.
  /// </summary>
  public string? Name { get; set; }

  /// <summary>
  /// Code, unique within the class. The member is matched by it on import.
  /// </summary>
  public string? Code { get; set; }

  /// <summary>
  /// Member type ID (e.g. "singleLinePlainText").
  /// </summary>
  public string? MemberType { get; set; }

  /// <summary>
  /// Parameters of the member type (e.g. {"isRequired": true, "maxLength": 128}). The related class of a relation is
  /// its code.
  /// </summary>
  public JsonObject? Parameters { get; set; }

  /// <summary>
  /// Whether the values are localized.
  /// </summary>
  public bool IsLocalizable { get; set; }

  /// <summary>
  /// Whether the member is the title of the objects.
  /// </summary>
  public bool IsTitle { get; set; }

  /// <summary>
  /// Whether the member is shown in the lists of the admin panel.
  /// </summary>
  public bool IsShownInList { get; set; }

  /// <summary>
  /// Whether the objects can be filtered by the member in the admin panel.
  /// </summary>
  public bool IsFilterable { get; set; }

  /// <summary>
  /// Position in the class.
  /// </summary>
  public int? Position { get; set; }
}
