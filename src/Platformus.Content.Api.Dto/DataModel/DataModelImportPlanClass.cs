// SPDX-FileCopyrightText: Dmitry Sikorsky <dmitry@sikorsky.pro>
// SPDX-License-Identifier: Apache-2.0

namespace Platformus.Content.Api.Dto;

/// <summary>
/// Class of a <see cref="DataModelImportPlan"/>.
/// </summary>
public class DataModelImportPlanClass
{
  /// <summary>
  /// Class name.
  /// </summary>
  public string? Name { get; set; }

  /// <summary>
  /// Class code.
  /// </summary>
  public string? Code { get; set; }

  /// <summary>
  /// What is done with the class, one of <see cref="DataModelImportActions"/>.
  /// </summary>
  public string? Action { get; set; }

  /// <summary>
  /// Errors of the class.
  /// </summary>
  public List<string> Errors { get; set; } = [];

  /// <summary>
  /// Members in the order of the file.
  /// </summary>
  public List<DataModelImportPlanMember> Members { get; set; } = [];
}
