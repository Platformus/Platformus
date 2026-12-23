// SPDX-FileCopyrightText: Dmitry Sikorsky <dmitry@sikorsky.pro>
// SPDX-License-Identifier: Apache-2.0

namespace Platformus.Content.Api.Dto;

/// <summary>
/// Member of a <see cref="DataModelImportPlanClass"/>.
/// </summary>
public class DataModelImportPlanMember
{
  /// <summary>
  /// Name.
  /// </summary>
  public string? Name { get; set; }

  /// <summary>
  /// Member code.
  /// </summary>
  public string? Code { get; set; }

  /// <summary>
  /// What is done with the member, one of <see cref="DataModelImportActions"/>.
  /// </summary>
  public string? Action { get; set; }

  /// <summary>
  /// Errors of the member.
  /// </summary>
  public List<string> Errors { get; set; } = [];
}
